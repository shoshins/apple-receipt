#nullable enable

using System;
using System.Collections.Generic;
using System.Formats.Asn1;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

namespace Apple.Receipt.Verificator.Tests
{
    /// <summary>
    /// Certificate hierarchy generated at test time: root, intermediate with the Apple WWDR marker extension, leaf with the receipt signing marker extension.
    /// </summary>
    internal sealed class TestCertificate : IDisposable
    {
        public TestCertificate(X509Certificate2 certificate, ECDsa key)
        {
            Certificate = certificate;
            Key = key;
        }

        public X509Certificate2 Certificate { get; }

        public ECDsa Key { get; }

        public byte[] Der => Certificate.RawData;

        public string Base64 => Convert.ToBase64String(Certificate.RawData);

        public void Dispose()
        {
            Certificate.Dispose();
            Key.Dispose();
        }
    }

    internal sealed class CertificateSpec
    {
        public string Subject { get; set; } = "CN=Test";
        public DateTimeOffset NotBefore { get; set; } = TestPki.DefaultNotBefore;
        public DateTimeOffset NotAfter { get; set; } = TestPki.DefaultNotAfter;
        public bool? CertificateAuthority { get; set; }
        public X509KeyUsageFlags? KeyUsage { get; set; }
        public string? MarkerOid { get; set; }
        public ECCurve Curve { get; set; } = ECCurve.NamedCurves.nistP256;
        public HashAlgorithmName Hash { get; set; } = HashAlgorithmName.SHA256;
        public List<X509Extension> ExtraExtensions { get; } = new List<X509Extension>();
    }

    internal static class TestPki
    {
        public const string LeafOid = "1.2.840.113635.100.6.11.1";
        public const string IntermediateOid = "1.2.840.113635.100.6.2.1";

        public static readonly DateTimeOffset Now = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        public static readonly DateTimeOffset SignedDate = Now.AddDays(-1);
        public static readonly DateTimeOffset DefaultNotBefore = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        public static readonly DateTimeOffset DefaultNotAfter = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

        private static long _serial = 1000;

        public static CertificateSpec RootSpec(string subject = "CN=Test Root CA, O=Test") => new CertificateSpec
        {
            Subject = subject,
            CertificateAuthority = true,
            KeyUsage = X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign,
            Hash = HashAlgorithmName.SHA384
        };

        public static CertificateSpec IntermediateSpec(string subject = "CN=Test WWDR Intermediate, O=Test") => new CertificateSpec
        {
            Subject = subject,
            CertificateAuthority = true,
            KeyUsage = X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign,
            MarkerOid = IntermediateOid,
            Hash = HashAlgorithmName.SHA384
        };

        public static CertificateSpec LeafSpec(string subject = "CN=Test Receipt Signing, O=Test") => new CertificateSpec
        {
            Subject = subject,
            CertificateAuthority = false,
            KeyUsage = X509KeyUsageFlags.DigitalSignature,
            MarkerOid = LeafOid
        };

        public static byte[] GetTbsCertificate(byte[] certificate) =>
            new AsnReader(certificate, AsnEncodingRules.DER).ReadSequence().ReadEncodedValue().ToArray();

        /// <summary>Builds a certificate from raw TBSCertificate bytes and an ECDSA issuer key, bypassing all platform checks.</summary>
        public static byte[] SignTbsCertificate(byte[] tbsCertificate, ECDsa issuerKey, HashAlgorithmName hash)
        {
            var oid = hash == HashAlgorithmName.SHA256 ? "1.2.840.10045.4.3.2" : hash == HashAlgorithmName.SHA384 ? "1.2.840.10045.4.3.3" : "1.2.840.10045.4.3.4";
            var writer = new AsnWriter(AsnEncodingRules.DER);
            using (writer.PushSequence())
            {
                writer.WriteEncodedValue(tbsCertificate);
                using (writer.PushSequence())
                {
                    writer.WriteObjectIdentifier(oid);
                }

                writer.WriteBitString(issuerKey.SignData(tbsCertificate, hash, DSASignatureFormat.Rfc3279DerSequence));
            }

            return writer.Encode();
        }

        public static TestCertificate CreateRoot(CertificateSpec? spec = null) => Issue(spec ?? RootSpec(), null);

        /// <summary>Issues a certificate signed by <paramref name="issuer"/>, or self-signed when it is null.</summary>
        public static TestCertificate Issue(CertificateSpec spec, TestCertificate? issuer, ECDsa? issuerKeyOverride = null, X500DistinguishedName? issuerNameOverride = null)
        {
            var key = ECDsa.Create(spec.Curve);
            var subject = new X500DistinguishedName(spec.Subject);
            var request = new CertificateRequest(subject, key, spec.Hash);
            if (spec.CertificateAuthority.HasValue)
            {
                request.CertificateExtensions.Add(new X509BasicConstraintsExtension(spec.CertificateAuthority.Value, false, 0, true));
            }

            if (spec.KeyUsage.HasValue)
            {
                request.CertificateExtensions.Add(new X509KeyUsageExtension(spec.KeyUsage.Value, true));
            }

            if (spec.MarkerOid is not null)
            {
                request.CertificateExtensions.Add(new X509Extension(new Oid(spec.MarkerOid), new byte[] { 0x05, 0x00 }, false));
            }

            foreach (var extension in spec.ExtraExtensions)
            {
                request.CertificateExtensions.Add(extension);
            }

            var signingKey = issuerKeyOverride ?? issuer?.Key ?? key;
            var issuerName = issuerNameOverride ?? issuer?.Certificate.SubjectName ?? subject;
            var serial = BitConverter.GetBytes(System.Threading.Interlocked.Increment(ref _serial));
            Array.Reverse(serial);
            var certificate = request.Create(issuerName, X509SignatureGenerator.CreateForECDsa(signingKey), spec.NotBefore, spec.NotAfter, serial);
            return new TestCertificate(certificate, key);
        }
    }

    /// <summary>
    /// A complete test chain and helpers to sign payloads with its leaf.
    /// </summary>
    internal sealed class TestChain : IDisposable
    {
        public TestChain(TestCertificate root, TestCertificate intermediate, TestCertificate leaf)
        {
            Root = root;
            Intermediate = intermediate;
            Leaf = leaf;
        }

        public TestCertificate Root { get; }
        public TestCertificate Intermediate { get; }
        public TestCertificate Leaf { get; }

        public string[] X5c => new[] { Leaf.Base64, Intermediate.Base64, Root.Base64 };

        public static TestChain Create(
            Action<CertificateSpec>? root = null,
            Action<CertificateSpec>? intermediate = null,
            Action<CertificateSpec>? leaf = null,
            string rootSubject = "CN=Test Root CA, O=Test")
        {
            var rootSpec = TestPki.RootSpec(rootSubject);
            root?.Invoke(rootSpec);
            var intermediateSpec = TestPki.IntermediateSpec();
            intermediate?.Invoke(intermediateSpec);
            var leafSpec = TestPki.LeafSpec();
            leaf?.Invoke(leafSpec);

            var rootCertificate = TestPki.CreateRoot(rootSpec);
            var intermediateCertificate = TestPki.Issue(intermediateSpec, rootCertificate);
            var leafCertificate = TestPki.Issue(leafSpec, intermediateCertificate);
            return new TestChain(rootCertificate, intermediateCertificate, leafCertificate);
        }

        public string Sign(string payloadJson) => Jws.Sign(Jws.Header(X5c), payloadJson, Leaf.Key);

        public void Dispose()
        {
            Leaf.Dispose();
            Intermediate.Dispose();
            Root.Dispose();
        }
    }

    internal static class Jws
    {
        public static string Header(IEnumerable<string>? x5c, string alg = "ES256")
        {
            using var buffer = new MemoryStream();
            using (var writer = new Utf8JsonWriter(buffer))
            {
                writer.WriteStartObject();
                writer.WriteString("alg", alg);
                if (x5c is not null)
                {
                    writer.WriteStartArray("x5c");
                    foreach (var certificate in x5c)
                    {
                        writer.WriteStringValue(certificate);
                    }

                    writer.WriteEndArray();
                }

                writer.WriteEndObject();
            }

            return Encoding.UTF8.GetString(buffer.ToArray());
        }

        public static string Sign(string headerJson, string payloadJson, ECDsa key, DSASignatureFormat format = DSASignatureFormat.IeeeP1363FixedFieldConcatenation)
        {
            var signingInput = Encode(headerJson) + "." + Encode(payloadJson);
            var signature = key.SignData(Encoding.ASCII.GetBytes(signingInput), HashAlgorithmName.SHA256, format);
            return signingInput + "." + Encode(signature);
        }

        public static string Unsigned(string headerJson, string payloadJson, string signature = "") =>
            Encode(headerJson) + "." + Encode(payloadJson) + "." + signature;

        public static string Encode(string text) => Encode(Encoding.UTF8.GetBytes(text));

        public static string Encode(byte[] data) => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        public static byte[] Decode(string segment)
        {
            var base64 = segment.Replace('-', '+').Replace('_', '/');
            return Convert.FromBase64String(base64 + new string('=', (4 - base64.Length % 4) % 4));
        }

        public static string TransactionPayload(
            string bundleId = "com.example.app",
            string environment = "Sandbox",
            DateTimeOffset? signedDate = null,
            long? appAppleId = null)
        {
            var date = (signedDate ?? TestPki.SignedDate).ToUnixTimeMilliseconds();
            var appId = appAppleId.HasValue ? $",\"appAppleId\":{appAppleId.Value}" : string.Empty;
            return $"{{\"transactionId\":\"2000000123\",\"bundleId\":\"{bundleId}\",\"environment\":\"{environment}\",\"signedDate\":{date}{appId}}}";
        }
    }
}
