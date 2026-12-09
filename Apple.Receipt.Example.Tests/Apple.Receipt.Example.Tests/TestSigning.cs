using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json;

namespace Apple.Receipt.Example.Tests
{
    /// <summary>
    /// Root, intermediate and leaf certificates generated at test time, shaped like the App Store signing chain,
    /// and compact ES256 JWS signing with the leaf key.
    /// </summary>
    internal sealed class TestSigning : IDisposable
    {
        private const string IntermediateOid = "1.2.840.113635.100.6.2.1";
        private const string LeafOid = "1.2.840.113635.100.6.11.1";

        public static readonly DateTimeOffset SignedDate = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
        private static readonly DateTimeOffset NotBefore = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        private static readonly DateTimeOffset NotAfter = new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);

        private readonly ECDsa _rootKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        private readonly ECDsa _intermediateKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        private readonly ECDsa _leafKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        private readonly X509Certificate2 _root;
        private readonly X509Certificate2 _intermediate;
        private readonly X509Certificate2 _leaf;

        public TestSigning()
        {
            _root = Issue("CN=Test Root CA", _rootKey, null, _rootKey, true, null, 1);
            _intermediate = Issue("CN=Test Intermediate CA", _intermediateKey, _root, _rootKey, true, IntermediateOid, 2);
            _leaf = Issue("CN=Test Signing", _leafKey, _intermediate, _intermediateKey, false, LeafOid, 3);
        }

        public byte[] RootCertificate => _root.RawData;

        public string Sign(object payload)
        {
            var header = new
            {
                alg = "ES256",
                x5c = new[] { _leaf.RawData, _intermediate.RawData, _root.RawData }
            };
            var signingInput = Encode(JsonSerializer.SerializeToUtf8Bytes(header)) + "." + Encode(JsonSerializer.SerializeToUtf8Bytes(payload));
            var signature = _leafKey.SignData(Encoding.ASCII.GetBytes(signingInput), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            return signingInput + "." + Encode(signature);
        }

        public void Dispose()
        {
            _leaf.Dispose();
            _intermediate.Dispose();
            _root.Dispose();
            _leafKey.Dispose();
            _intermediateKey.Dispose();
            _rootKey.Dispose();
        }

        private static X509Certificate2 Issue(string subject, ECDsa key, X509Certificate2 issuer, ECDsa issuerKey, bool ca, string markerOid, byte serial)
        {
            var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256);
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(ca, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(
                ca ? X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign : X509KeyUsageFlags.DigitalSignature, true));
            if (markerOid != null)
            {
                request.CertificateExtensions.Add(new X509Extension(new Oid(markerOid), new byte[] { 0x05, 0x00 }, false));
            }

            var issuerName = issuer?.SubjectName ?? request.SubjectName;
            return request.Create(issuerName, X509SignatureGenerator.CreateForECDsa(issuerKey), NotBefore, NotAfter, new[] { serial });
        }

        private static string Encode(byte[] data) => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
