#nullable enable

using System;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Apple.Receipt.Verificator.Services.Internal
{
    internal enum RevocationStatus
    {
        Good,
        Revoked,
        Unknown,
        Failed
    }

    internal interface IRevocationChecker
    {
        /// <summary>
        /// Checks the revocation status of the leaf and intermediate of an already validated chain.
        /// </summary>
        RevocationStatus Check(ParsedCertificate leaf, ParsedCertificate intermediate, ParsedCertificate root, DateTimeOffset now);
    }

    /// <summary>
    /// Online revocation check through the platform chain engine (OCSP or CRL as published in the certificates).
    /// The chain itself has already been validated manually; the platform result is only accepted if it built exactly the same path.
    /// </summary>
    internal sealed class X509ChainRevocationChecker : IRevocationChecker
    {
        private static readonly TimeSpan UrlRetrievalTimeout = TimeSpan.FromSeconds(30);

        public RevocationStatus Check(ParsedCertificate leaf, ParsedCertificate intermediate, ParsedCertificate root, DateTimeOffset now)
        {
            using var chain = new X509Chain();
            var policy = chain.ChainPolicy;
            policy.TrustMode = X509ChainTrustMode.CustomRootTrust;
            policy.CustomTrustStore.Add(root.Certificate);
            policy.ExtraStore.Add(intermediate.Certificate);
            policy.DisableCertificateDownloads = true;
            policy.RevocationMode = X509RevocationMode.Online;
            policy.RevocationFlag = X509RevocationFlag.ExcludeRoot;
            policy.UrlRetrievalTimeout = UrlRetrievalTimeout;
            policy.VerificationTime = now.UtcDateTime;
            policy.VerificationFlags = X509VerificationFlags.NoFlag;

            try
            {
                chain.Build(leaf.Certificate);

                var elements = chain.ChainElements;
                if (elements.Count != 3
                    || !elements[0].Certificate.RawData.AsSpan().SequenceEqual(leaf.RawData)
                    || !elements[1].Certificate.RawData.AsSpan().SequenceEqual(intermediate.RawData)
                    || !elements[2].Certificate.RawData.AsSpan().SequenceEqual(root.RawData))
                {
                    return RevocationStatus.Failed;
                }

                var flags = chain.ChainStatus.Aggregate(X509ChainStatusFlags.NoError, (all, status) => all | status.Status);
                if ((flags & X509ChainStatusFlags.Revoked) != 0)
                {
                    return RevocationStatus.Revoked;
                }

                if ((flags & (X509ChainStatusFlags.RevocationStatusUnknown | X509ChainStatusFlags.OfflineRevocation)) != 0)
                {
                    return RevocationStatus.Unknown;
                }

                return flags == X509ChainStatusFlags.NoError ? RevocationStatus.Good : RevocationStatus.Failed;
            }
            catch (CryptographicException)
            {
                return RevocationStatus.Unknown;
            }
            finally
            {
                foreach (var element in chain.ChainElements)
                {
                    element.Certificate.Dispose();
                }
            }
        }
    }
}
