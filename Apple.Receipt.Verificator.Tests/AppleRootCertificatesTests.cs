#nullable enable

using System;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Apple.Receipt.Verificator.Services.Internal;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    public class AppleRootCertificatesTests
    {
        // Published at https://www.apple.com/certificateauthority/ for Apple Root CA - G3.
        private const string ExpectedSha256 = "63343ABFB89A6A03EBB57E9B3F5FA7BE7C4F5C756F3017B3A8C488C3653E9179";

        [Fact]
        public void EmbeddedRoot_HasExpectedFingerprint()
        {
            var der = AppleRootCertificates.GetAppleRootCaG3();

            Assert.Equal(ExpectedSha256, Convert.ToHexString(SHA256.HashData(der)));
            Assert.Equal(ExpectedSha256, AppleRootCertificates.AppleRootCaG3Sha256Fingerprint);
        }

        [Fact]
        public void EmbeddedRoot_IsSelfSignedP384AppleRootCaG3()
        {
            using var root = ParsedCertificate.TryParse(AppleRootCertificates.GetAppleRootCaG3());

            Assert.NotNull(root);
            Assert.Equal("C=US, O=Apple Inc., OU=Apple Certification Authority, CN=Apple Root CA - G3", root!.Certificate.Subject);
            Assert.Equal(root.Certificate.SubjectName.RawData, root.Certificate.IssuerName.RawData);
            Assert.True(root.IsSignedBy(root));
            using var key = root.Certificate.GetECDsaPublicKey();
            Assert.NotNull(key);
            Assert.Equal(384, key!.KeySize);
            Assert.Equal("1.3.132.0.34", key.ExportParameters(false).Curve.Oid.Value);
            Assert.True(root.Certificate.Extensions.OfType<X509BasicConstraintsExtension>().Single().CertificateAuthority);
            Assert.Equal(new DateTimeOffset(2014, 4, 30, 18, 19, 6, TimeSpan.Zero), new DateTimeOffset(root.Certificate.NotBefore.ToUniversalTime()));
            Assert.Equal(new DateTimeOffset(2039, 4, 30, 18, 19, 6, TimeSpan.Zero), new DateTimeOffset(root.Certificate.NotAfter.ToUniversalTime()));
        }

        [Fact]
        public void EmbeddedRoot_ReturnsIndependentCopies()
        {
            var first = AppleRootCertificates.GetAppleRootCaG3();
            first[0] ^= 0xFF;

            Assert.Equal(ExpectedSha256, Convert.ToHexString(SHA256.HashData(AppleRootCertificates.GetAppleRootCaG3())));
        }
    }
}
