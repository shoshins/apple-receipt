#nullable enable

using System;
using System.Formats.Asn1;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Models.AppStoreServer;
using Apple.Receipt.Verificator.Services.Internal;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    /// <summary>
    /// Accept and reject scenarios for complete signed data and for the certificate chain alone, with certificates generated at test time.
    /// </summary>
    public class ChainScenarioTests : IDisposable
    {
        private static readonly DateTimeOffset FarFuture = new DateTimeOffset(2042, 1, 1, 0, 0, 0, TimeSpan.Zero);

        private readonly TestChain _chain = TestChain.Create();

        public void Dispose() => _chain.Dispose();

        private static VerificationFailure Reject(Action action) => Assert.Throws<VerificationException>(action).Reason;

        private CertificateChainVerifier ChainVerifier(IRevocationChecker? revocation = null, TimeProvider? time = null) =>
            new CertificateChainVerifier(new[] { _chain.Root.Der }, revocation ?? new FakeRevocationChecker(RevocationStatus.Unknown), time ?? new FakeTimeProvider(TestPki.Now));

        [Fact]
        public void ValidChain_ReturnsLeafPublicKey()
        {
            using var verifier = ChainVerifier();

            using var key = verifier.Verify(_chain.X5c, TestPki.Now, false);

            Assert.Equal(_chain.Leaf.Key.ExportSubjectPublicKeyInfo(), key.ExportSubjectPublicKeyInfo());
        }

        [Fact]
        public void IntermediateWithoutAppleOid_IsMissingAppleExtension()
        {
            using var chain = TestChain.Create(intermediate: spec => spec.MarkerOid = null);
            using var verifier = new CertificateChainVerifier(new[] { chain.Root.Der }, new FakeRevocationChecker(), TimeProvider.System);

            Assert.Equal(VerificationFailure.MissingAppleExtension, Reject(() => verifier.Verify(chain.X5c, TestPki.Now, false)));
        }

        [Fact]
        public void LeafWithoutAppleOid_IsMissingAppleExtension()
        {
            using var chain = TestChain.Create(leaf: spec => spec.MarkerOid = null);
            using var verifier = new CertificateChainVerifier(new[] { chain.Root.Der }, new FakeRevocationChecker(), TimeProvider.System);

            Assert.Equal(VerificationFailure.MissingAppleExtension, Reject(() => verifier.Verify(chain.X5c, TestPki.Now, false)));
        }

        private static X509Extension ExtendedKeyUsage(bool critical) =>
            new X509EnhancedKeyUsageExtension(new OidCollection { new Oid("1.3.6.1.5.5.7.3.3") }, critical);

        private static X509Extension CertificatePolicies(bool critical)
        {
            // certificatePolicies with the single policy anyPolicy.
            var writer = new AsnWriter(AsnEncodingRules.DER);
            using (writer.PushSequence())
            using (writer.PushSequence())
            {
                writer.WriteObjectIdentifier("2.5.29.32.0");
            }

            return new X509Extension(new Oid("2.5.29.32"), writer.Encode(), critical);
        }

        [Fact]
        public void LeafWithCriticalExtendedKeyUsage_IsInvalidChain()
        {
            using var chain = TestChain.Create(leaf: spec => spec.ExtraExtensions.Add(ExtendedKeyUsage(true)));
            using var verifier = new CertificateChainVerifier(new[] { chain.Root.Der }, new FakeRevocationChecker(), TimeProvider.System);

            Assert.Equal(VerificationFailure.InvalidChain, Reject(() => verifier.Verify(chain.X5c, TestPki.Now, false)));
        }

        [Fact]
        public void LeafWithCriticalCertificatePolicies_IsInvalidChain()
        {
            using var chain = TestChain.Create(leaf: spec => spec.ExtraExtensions.Add(CertificatePolicies(true)));
            using var verifier = new CertificateChainVerifier(new[] { chain.Root.Der }, new FakeRevocationChecker(), TimeProvider.System);

            Assert.Equal(VerificationFailure.InvalidChain, Reject(() => verifier.Verify(chain.X5c, TestPki.Now, false)));
        }

        [Fact]
        public void IntermediateWithCriticalCertificatePolicies_IsInvalidChain()
        {
            using var chain = TestChain.Create(intermediate: spec => spec.ExtraExtensions.Add(CertificatePolicies(true)));
            using var verifier = new CertificateChainVerifier(new[] { chain.Root.Der }, new FakeRevocationChecker(), TimeProvider.System);

            Assert.Equal(VerificationFailure.InvalidChain, Reject(() => verifier.Verify(chain.X5c, TestPki.Now, false)));
        }

        [Fact]
        public void NonCriticalExtendedKeyUsageAndCertificatePolicies_AreAccepted()
        {
            using var chain = TestChain.Create(
                intermediate: spec => spec.ExtraExtensions.Add(CertificatePolicies(false)),
                leaf: spec =>
                {
                    spec.ExtraExtensions.Add(ExtendedKeyUsage(false));
                    spec.ExtraExtensions.Add(CertificatePolicies(false));
                });
            using var verifier = new CertificateChainVerifier(new[] { chain.Root.Der }, new FakeRevocationChecker(), TimeProvider.System);

            verifier.Verify(chain.X5c, TestPki.Now, false).Dispose();
        }

        [Fact]
        public void CriticalAppleMarkerExtensions_AreAccepted()
        {
            using var chain = TestChain.Create(
                intermediate: spec =>
                {
                    spec.MarkerOid = null;
                    spec.ExtraExtensions.Add(new X509Extension(new Oid(TestPki.IntermediateOid), new byte[] { 0x05, 0x00 }, true));
                },
                leaf: spec =>
                {
                    spec.MarkerOid = null;
                    spec.ExtraExtensions.Add(new X509Extension(new Oid(TestPki.LeafOid), new byte[] { 0x05, 0x00 }, true));
                });
            using var verifier = new CertificateChainVerifier(new[] { chain.Root.Der }, new FakeRevocationChecker(), TimeProvider.System);

            verifier.Verify(chain.X5c, TestPki.Now, false).Dispose();
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void LeafThatIsACa_IsInvalidChain(bool intermediatePathLengthZero)
        {
            using var chain = TestChain.Create(
                intermediate: spec =>
                {
                    if (intermediatePathLengthZero)
                    {
                        spec.CertificateAuthority = null;
                        spec.ExtraExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
                    }
                },
                leaf: spec => spec.CertificateAuthority = true);
            using var verifier = new CertificateChainVerifier(new[] { chain.Root.Der }, new FakeRevocationChecker(), TimeProvider.System);

            Assert.Equal(VerificationFailure.InvalidChain, Reject(() => verifier.Verify(chain.X5c, TestPki.Now, false)));
        }

        [Fact]
        public void IntermediateWithPathLengthZero_IsAccepted()
        {
            using var chain = TestChain.Create(intermediate: spec =>
            {
                spec.CertificateAuthority = null;
                spec.ExtraExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
            });
            using var verifier = new CertificateChainVerifier(new[] { chain.Root.Der }, new FakeRevocationChecker(), TimeProvider.System);

            verifier.Verify(chain.X5c, TestPki.Now, false).Dispose();
        }

        [Fact]
        public void TwoCertificates_IsInvalidChainLength()
        {
            using var verifier = ChainVerifier();

            Assert.Equal(VerificationFailure.InvalidChainLength, Reject(() => verifier.Verify(new[] { _chain.Intermediate.Base64, _chain.Root.Base64 }, TestPki.Now, false)));
        }

        [Fact]
        public void MalformedBase64_IsInvalidCertificate()
        {
            using var verifier = ChainVerifier();

            Assert.Equal(VerificationFailure.InvalidCertificate, Reject(() => verifier.Verify(new[] { _chain.Leaf.Base64 + "a", _chain.Intermediate.Base64, _chain.Root.Base64 }, TestPki.Now, false)));
        }

        [Fact]
        public void NotACertificate_IsInvalidCertificate()
        {
            using var verifier = ChainVerifier();
            var notACertificate = Convert.ToBase64String(Encoding.UTF8.GetBytes("not a certificate"));

            Assert.Equal(VerificationFailure.InvalidCertificate, Reject(() => verifier.Verify(new[] { notACertificate, _chain.Intermediate.Base64, _chain.Root.Base64 }, TestPki.Now, false)));
        }

        [Fact]
        public void ValidChainAtFarFutureDate_IsCertificateExpired()
        {
            using var verifier = ChainVerifier();

            Assert.Equal(VerificationFailure.CertificateExpired, Reject(() => verifier.Verify(_chain.X5c, FarFuture, false)));
        }

        [Fact]
        public void MalformedOrMissingRoots_AreRejectedOnConstruction()
        {
            Assert.Throws<ArgumentException>(() => new CertificateChainVerifier(new[] { new byte[] { 0, 1, 2 } }, new FakeRevocationChecker(), TimeProvider.System));
            Assert.Throws<ArgumentException>(() => new CertificateChainVerifier(Array.Empty<byte[]>(), new FakeRevocationChecker(), TimeProvider.System));
        }

        [Fact]
        public void ChainOfAnotherRoot_IsUntrusted()
        {
            using var other = TestChain.Create();
            using var verifier = new CertificateChainVerifier(new[] { other.Root.Der }, new FakeRevocationChecker(), TimeProvider.System);

            Assert.Equal(VerificationFailure.UntrustedChain, Reject(() => verifier.Verify(_chain.X5c, TestPki.Now, false)));
        }

        [Fact]
        public void PresentedRootIsAnotherCertificateWithTheSameKeyAndSubject_IsAccepted()
        {
            // The trusted root and the presented x5c[2] are different certificates for the same key and subject; only the
            // configured root decides trust, so the chain is accepted.
            using var reissuedRoot = ReissueSelfSigned(_chain.Root);
            Assert.NotEqual(_chain.Root.Der, reissuedRoot.RawData);
            using var verifier = VerifierFactory.Create(_chain.Root.Der);
            var x5c = new[] { _chain.Leaf.Base64, _chain.Intermediate.Base64, Convert.ToBase64String(reissuedRoot.RawData) };

            var transaction = verifier.VerifyAndDecodeTransaction(Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), _chain.Leaf.Key));

            Assert.Equal("2000000123", transaction.TransactionId);
        }

        [Fact]
        public void RevocationResult_IsCachedForFifteenMinutes()
        {
            var revocation = new FakeRevocationChecker(RevocationStatus.Good);
            var time = new FakeTimeProvider(TestPki.Now);
            using var verifier = ChainVerifier(revocation, time);

            verifier.Verify(_chain.X5c, time.GetUtcNow(), true).Dispose();
            time.Advance(TimeSpan.FromSeconds(1));
            verifier.Verify(_chain.X5c, time.GetUtcNow(), true).Dispose();
            Assert.Equal(1, revocation.Calls);

            time.Advance(TimeSpan.FromMinutes(15));
            verifier.Verify(_chain.X5c, time.GetUtcNow(), true).Dispose();
            Assert.Equal(2, revocation.Calls);
        }

        [Fact]
        public void RevocationResult_IsCachedPerChain()
        {
            var revocation = new FakeRevocationChecker(RevocationStatus.Good);
            var time = new FakeTimeProvider(TestPki.Now);
            using var other = TestChain.Create();
            using var verifier = new CertificateChainVerifier(new[] { _chain.Root.Der, other.Root.Der }, revocation, time);

            verifier.Verify(_chain.X5c, time.GetUtcNow(), true).Dispose();
            verifier.Verify(other.X5c, time.GetUtcNow(), true).Dispose();

            Assert.Equal(2, revocation.Calls);
        }

        [Fact]
        public void MissingX5cHeader_IsMissingCertificateChain()
        {
            using var verifier = VerifierFactory.Create(_chain.Root.Der);

            var jws = Jws.Sign(Jws.Header(null), Jws.TransactionPayload(), _chain.Leaf.Key);

            Assert.Equal(VerificationFailure.MissingCertificateChain, Reject(() => verifier.VerifyAndDecodeTransaction(jws)));
        }

        [Fact]
        public void SingleCertificateJws_LikeXcodeSignedData_IsInvalidChainLength()
        {
            using var selfSigned = TestPki.CreateRoot(TestPki.LeafSpec("CN=Local StoreKit Signing"));
            using var verifier = VerifierFactory.Create(_chain.Root.Der, AppleReceiptVerificationType.Production, 1234);

            var jws = Jws.Sign(Jws.Header(new[] { selfSigned.Base64 }), Jws.TransactionPayload(environment: "Production"), selfSigned.Key);

            Assert.Equal(VerificationFailure.InvalidChainLength, Reject(() => verifier.VerifyAndDecodeTransaction(jws)));
        }

        [Fact]
        public void LegacyReceiptShapedString_IsInvalidFormat()
        {
            var legacy = Convert.ToBase64String(Encoding.UTF8.GetBytes("{\n\t\"signature\" = \"QUJD\";\n\t\"purchase-info\" = \"REVG\";\n\t\"environment\" = \"Sandbox\";\n\t\"pod\" = \"7\";\n\t\"signing-status\" = \"0\";\n}"));
            using var verifier = VerifierFactory.Create(_chain.Root.Der);

            Assert.Equal(VerificationFailure.InvalidFormat, Reject(() => verifier.VerifyAndDecodeTransaction(legacy)));
        }

        [Theory]
        [InlineData("a.b.c.d")]
        [InlineData("a.b.c")]
        public void MalformedJwt_IsInvalidFormat(string input)
        {
            using var verifier = VerifierFactory.Create(_chain.Root.Der);

            Assert.Equal(VerificationFailure.InvalidFormat, Reject(() => verifier.VerifyAndDecodeNotification(input)));
        }

        private static X509Certificate2 ReissueSelfSigned(TestCertificate root)
        {
            var request = new CertificateRequest(root.Certificate.SubjectName, root.Key, HashAlgorithmName.SHA384);
            request.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
            request.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
            return request.Create(root.Certificate.SubjectName, X509SignatureGenerator.CreateForECDsa(root.Key), TestPki.DefaultNotBefore, TestPki.DefaultNotAfter, new byte[] { 0x7A, 0x01 });
        }
    }
}
