#nullable enable

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Apple.Receipt.Verificator.Models.AppStoreServer;

namespace Apple.Receipt.Verificator.Services.Internal
{
    /// <summary>
    /// Validates the x5c chain of App Store signed data: leaf, Apple WWDR intermediate and root, where the intermediate
    /// must be issued by one of the configured trusted roots. Path building is done here instead of X509Chain so that the
    /// result does not depend on the operating system's chain engine or certificate stores.
    /// Checked are issuer and subject names, issuer signatures, validity at the effective time, CA and key usage constraints,
    /// the Apple marker extensions and that every critical extension is one of those enforced here; trust comes only from
    /// the configured roots.
    /// </summary>
    internal sealed class CertificateChainVerifier : IDisposable
    {
        internal const int ExpectedChainLength = 3;
        internal const string LeafMarkerOid = "1.2.840.113635.100.6.11.1";
        internal const string IntermediateMarkerOid = "1.2.840.113635.100.6.2.1";

        internal const int MaxCacheSize = 32;
        internal static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(15);

        private const string BasicConstraintsOid = "2.5.29.19";
        private const string KeyUsageOid = "2.5.29.15";
        private const string P256Oid = "1.2.840.10045.3.1.7";

        // Critical extensions this verifier enforces; the marker extensions are checked for presence.
        private static readonly HashSet<string> KnownCriticalExtensions = new HashSet<string>(StringComparer.Ordinal)
        {
            BasicConstraintsOid,
            KeyUsageOid,
            LeafMarkerOid,
            IntermediateMarkerOid
        };

        private readonly List<ParsedCertificate> _trustedRoots;
        private readonly IRevocationChecker _revocationChecker;
        private readonly TimeProvider _timeProvider;
        private readonly ConcurrentDictionary<string, DateTimeOffset> _revocationCache = new ConcurrentDictionary<string, DateTimeOffset>(StringComparer.Ordinal);

        public CertificateChainVerifier(IEnumerable<byte[]> trustedRoots, IRevocationChecker revocationChecker, TimeProvider timeProvider)
        {
            _revocationChecker = revocationChecker;
            _timeProvider = timeProvider;
            _trustedRoots = new List<ParsedCertificate>();
            foreach (var der in trustedRoots)
            {
                var root = ParsedCertificate.TryParse(der);
                if (root is null)
                {
                    Dispose();
                    throw new ArgumentException("A trusted root certificate is not a DER-encoded X.509 certificate.", nameof(trustedRoots));
                }

                using (var key = root.Certificate.GetECDsaPublicKey())
                {
                    if (key is null)
                    {
                        root.Dispose();
                        Dispose();
                        throw new ArgumentException("Trusted root certificates must have an EC public key.", nameof(trustedRoots));
                    }
                }

                _trustedRoots.Add(root);
            }

            if (_trustedRoots.Count == 0)
            {
                throw new ArgumentException("At least one trusted root certificate is required.", nameof(trustedRoots));
            }
        }

        internal int RevocationCacheCount => _revocationCache.Count;

        /// <summary>
        /// Validates the chain at <paramref name="effectiveDate"/>, passes the leaf's key to <paramref name="verifySignature"/> and
        /// then, when requested, checks revocation at the current time. Returns the leaf's P-256 public key; the caller owns it.
        /// </summary>
        public ECDsa Verify(IReadOnlyList<string> x5c, DateTimeOffset effectiveDate, bool checkRevocation, Action<ECDsa>? verifySignature = null)
        {
            if (x5c.Count != ExpectedChainLength)
            {
                throw new VerificationException(VerificationFailure.InvalidChainLength, $"Expected {ExpectedChainLength} certificates, found {x5c.Count}.");
            }

            var parsed = new List<ParsedCertificate>(ExpectedChainLength);
            try
            {
                foreach (var encoded in x5c)
                {
                    parsed.Add(DecodeCertificate(encoded));
                }

                var leaf = parsed[0];
                var intermediate = parsed[1];

                // The third x5c certificate is parsed but not trusted: like Apple's libraries, the intermediate must be
                // issued by a configured root, whatever the presented root is.
                var root = FindIssuingRoot(intermediate)
                    ?? throw new VerificationException(VerificationFailure.UntrustedChain, "The intermediate certificate was not issued by a trusted root.");

                if (!leaf.Certificate.IssuerName.RawData.AsSpan().SequenceEqual(intermediate.Certificate.SubjectName.RawData)
                    || !leaf.IsSignedBy(intermediate))
                {
                    throw new VerificationException(VerificationFailure.InvalidChain, "The leaf certificate was not issued by the intermediate certificate.");
                }

                try
                {
                    CheckIntermediateConstraints(intermediate.Certificate);
                    CheckLeafConstraints(leaf.Certificate);
                }
                catch (CryptographicException)
                {
                    throw new VerificationException(VerificationFailure.InvalidCertificate, "A certificate extension could not be decoded.");
                }

                CheckValidity(leaf.Certificate, effectiveDate, "leaf");
                CheckValidity(intermediate.Certificate, effectiveDate, "intermediate");
                CheckValidity(root.Certificate, effectiveDate, "root");

                var leafKey = GetP256Key(leaf.Certificate);
                try
                {
                    verifySignature?.Invoke(leafKey);
                    if (checkRevocation)
                    {
                        CheckRevocation(leaf, intermediate, root);
                    }

                    return leafKey;
                }
                catch
                {
                    leafKey.Dispose();
                    throw;
                }
            }
            finally
            {
                foreach (var certificate in parsed)
                {
                    certificate.Dispose();
                }
            }
        }

        private static ParsedCertificate DecodeCertificate(string encoded)
        {
            // Base64 of the maximum certificate size; larger strings are rejected before decoding.
            if (encoded.Length > (ParsedCertificate.MaxCertificateSize + 2) / 3 * 4)
            {
                throw new VerificationException(VerificationFailure.InvalidCertificate, "A certificate in the chain is too large.");
            }

            var buffer = new byte[encoded.Length * 3 / 4 + 3];
            if (!Convert.TryFromBase64String(encoded, buffer, out var written))
            {
                throw new VerificationException(VerificationFailure.InvalidCertificate, "A certificate in the chain is not valid base64.");
            }

            return ParsedCertificate.TryParse(buffer.AsSpan(0, written).ToArray())
                ?? throw new VerificationException(VerificationFailure.InvalidCertificate, "A certificate in the chain is not a DER-encoded X.509 certificate.");
        }

        private ParsedCertificate? FindIssuingRoot(ParsedCertificate intermediate)
        {
            foreach (var root in _trustedRoots)
            {
                if (intermediate.Certificate.IssuerName.RawData.AsSpan().SequenceEqual(root.Certificate.SubjectName.RawData)
                    && intermediate.IsSignedBy(root))
                {
                    return root;
                }
            }

            return null;
        }

        private static void CheckIntermediateConstraints(X509Certificate2 intermediate)
        {
            CheckExtensions(intermediate, "intermediate");

            var basicConstraints = intermediate.Extensions.OfType<X509BasicConstraintsExtension>().SingleOrDefault();
            if (basicConstraints is null || !basicConstraints.CertificateAuthority)
            {
                throw new VerificationException(VerificationFailure.InvalidChain, "The intermediate certificate is not a CA certificate.");
            }

            var keyUsage = intermediate.Extensions.OfType<X509KeyUsageExtension>().SingleOrDefault();
            if (keyUsage is not null && (keyUsage.KeyUsages & X509KeyUsageFlags.KeyCertSign) == 0)
            {
                throw new VerificationException(VerificationFailure.InvalidChain, "The intermediate certificate may not sign certificates.");
            }

            if (intermediate.Extensions[IntermediateMarkerOid] is null)
            {
                throw new VerificationException(VerificationFailure.MissingAppleExtension, $"The intermediate certificate does not contain extension {IntermediateMarkerOid}.");
            }
        }

        private static void CheckLeafConstraints(X509Certificate2 leaf)
        {
            CheckExtensions(leaf, "leaf");

            var basicConstraints = leaf.Extensions.OfType<X509BasicConstraintsExtension>().SingleOrDefault();
            if (basicConstraints is not null && basicConstraints.CertificateAuthority)
            {
                throw new VerificationException(VerificationFailure.InvalidChain, "The leaf certificate is a CA certificate.");
            }

            var keyUsage = leaf.Extensions.OfType<X509KeyUsageExtension>().SingleOrDefault();
            if (keyUsage is not null && (keyUsage.KeyUsages & X509KeyUsageFlags.DigitalSignature) == 0)
            {
                throw new VerificationException(VerificationFailure.InvalidChain, "The leaf certificate may not be used for digital signatures.");
            }

            if (leaf.Extensions[LeafMarkerOid] is null)
            {
                throw new VerificationException(VerificationFailure.MissingAppleExtension, $"The leaf certificate does not contain extension {LeafMarkerOid}.");
            }
        }

        private static void CheckExtensions(X509Certificate2 certificate, string role)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var extension in certificate.Extensions)
            {
                var oid = extension.Oid?.Value ?? string.Empty;
                if (!seen.Add(oid))
                {
                    throw new VerificationException(VerificationFailure.InvalidChain, $"The {role} certificate contains a duplicate extension.");
                }

                if (extension.Critical && !KnownCriticalExtensions.Contains(oid))
                {
                    throw new VerificationException(VerificationFailure.InvalidChain, $"The {role} certificate contains an unsupported critical extension.");
                }
            }
        }

        private static void CheckValidity(X509Certificate2 certificate, DateTimeOffset at, string role)
        {
            if (at < new DateTimeOffset(certificate.NotBefore.ToUniversalTime()))
            {
                throw new VerificationException(VerificationFailure.CertificateNotYetValid, $"The {role} certificate is not yet valid at the validation time.");
            }

            if (at > new DateTimeOffset(certificate.NotAfter.ToUniversalTime()))
            {
                throw new VerificationException(VerificationFailure.CertificateExpired, $"The {role} certificate has expired at the validation time.");
            }
        }

        private static ECDsa GetP256Key(X509Certificate2 leaf)
        {
            ECDsa? key = null;
            try
            {
                key = leaf.GetECDsaPublicKey();
                if (key is not null && key.KeySize == 256 && key.ExportParameters(false).Curve.Oid?.Value == P256Oid)
                {
                    return key;
                }
            }
            catch (CryptographicException)
            {
            }

            key?.Dispose();
            throw new VerificationException(VerificationFailure.InvalidCertificate, "The leaf certificate does not contain a P-256 public key.");
        }

        private void CheckRevocation(ParsedCertificate leaf, ParsedCertificate intermediate, ParsedCertificate root)
        {
            var now = _timeProvider.GetUtcNow();
            var cacheKey = string.Concat(
                Convert.ToBase64String(SHA256.HashData(leaf.RawData)), ".",
                Convert.ToBase64String(SHA256.HashData(intermediate.RawData)), ".",
                Convert.ToBase64String(SHA256.HashData(root.RawData)));

            if (_revocationCache.TryGetValue(cacheKey, out var expires) && expires > now)
            {
                return;
            }

            switch (_revocationChecker.Check(leaf, intermediate, root, now))
            {
                case RevocationStatus.Good:
                    break;
                case RevocationStatus.Revoked:
                    throw new VerificationException(VerificationFailure.CertificateRevoked, "A certificate in the chain is revoked.");
                case RevocationStatus.Unknown:
                    throw new VerificationException(VerificationFailure.RevocationCheckFailed, "The revocation status of the chain could not be determined.");
                default:
                    throw new VerificationException(VerificationFailure.InvalidChain, "The platform chain engine did not confirm the validated chain.");
            }

            _revocationCache[cacheKey] = now + CacheLifetime;
            if (_revocationCache.Count > MaxCacheSize)
            {
                foreach (var entry in _revocationCache)
                {
                    if (entry.Value <= now)
                    {
                        _revocationCache.TryRemove(entry.Key, out _);
                    }
                }

                if (_revocationCache.Count > MaxCacheSize)
                {
                    _revocationCache.Clear();
                    _revocationCache[cacheKey] = now + CacheLifetime;
                }
            }
        }

        public void Dispose()
        {
            foreach (var root in _trustedRoots)
            {
                root.Dispose();
            }

            _trustedRoots.Clear();
        }
    }
}
