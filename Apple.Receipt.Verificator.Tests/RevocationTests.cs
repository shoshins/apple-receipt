#nullable enable

using System;
using System.Security.Cryptography;
using Apple.Receipt.Verificator.Models.AppStoreServer;
using Apple.Receipt.Verificator.Services.Internal;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    public class RevocationTests : IDisposable
    {
        private readonly TestChain _chain = TestChain.Create();

        public void Dispose() => _chain.Dispose();

        [Fact]
        public void OnlineChecks_GoodStatus_ValidatesAtCurrentTime()
        {
            var revocation = new FakeRevocationChecker(RevocationStatus.Good);
            using var verifier = VerifierFactory.Create(_chain.Root.Der, onlineChecks: true, revocationChecker: revocation);

            var result = verifier.Verify(_chain.Sign(Jws.TransactionPayload(signedDate: TestPki.Now.AddDays(-100))));

            Assert.Equal(TestPki.Now, result.ValidationTime);
            Assert.Equal(TestPki.Now, revocation.LastCheckTime);
            Assert.Equal(1, revocation.Calls);
        }

        [Fact]
        public void OnlineChecks_Revoked_IsRejected()
        {
            using var verifier = VerifierFactory.Create(_chain.Root.Der, onlineChecks: true, revocationChecker: new FakeRevocationChecker(RevocationStatus.Revoked));

            var exception = Assert.Throws<VerificationException>(() => verifier.Verify(_chain.Sign(Jws.TransactionPayload())));

            Assert.Equal(VerificationFailure.CertificateRevoked, exception.Reason);
            Assert.False(exception.IsRetryable);
        }

        [Fact]
        public void OnlineChecks_UnknownStatus_IsRetryableFailure()
        {
            using var verifier = VerifierFactory.Create(_chain.Root.Der, onlineChecks: true, revocationChecker: new FakeRevocationChecker(RevocationStatus.Unknown));

            var exception = Assert.Throws<VerificationException>(() => verifier.Verify(_chain.Sign(Jws.TransactionPayload())));

            Assert.Equal(VerificationFailure.RevocationCheckFailed, exception.Reason);
            Assert.True(exception.IsRetryable);
        }

        [Fact]
        public void OnlineChecks_PlatformDisagrees_IsInvalidChain()
        {
            using var verifier = VerifierFactory.Create(_chain.Root.Der, onlineChecks: true, revocationChecker: new FakeRevocationChecker(RevocationStatus.Failed));

            Assert.Equal(VerificationFailure.InvalidChain, Assert.Throws<VerificationException>(() => verifier.Verify(_chain.Sign(Jws.TransactionPayload()))).Reason);
        }

        [Fact]
        public void OnlineChecks_FailedResultIsNotCached()
        {
            var revocation = new FakeRevocationChecker(RevocationStatus.Unknown);
            using var verifier = VerifierFactory.Create(_chain.Root.Der, onlineChecks: true, revocationChecker: revocation);
            var jws = _chain.Sign(Jws.TransactionPayload());

            Assert.Throws<VerificationException>(() => verifier.Verify(jws));
            revocation.Status = RevocationStatus.Good;
            verifier.Verify(jws);
            verifier.Verify(jws);

            Assert.Equal(2, revocation.Calls);
        }

        [Fact]
        public void OnlineChecks_RevocationIsNotCheckedForInvalidChains()
        {
            var revocation = new FakeRevocationChecker(RevocationStatus.Good);
            using var attacker = TestChain.Create();
            using var verifier = VerifierFactory.Create(_chain.Root.Der, onlineChecks: true, revocationChecker: revocation);

            Assert.Equal(VerificationFailure.UntrustedChain, Assert.Throws<VerificationException>(() => verifier.Verify(attacker.Sign(Jws.TransactionPayload()))).Reason);
            Assert.Equal(0, revocation.Calls);
        }

        [Fact]
        public void OnlineChecks_InvalidSignatureOverValidChain_DoesNotCheckRevocation()
        {
            var revocation = new FakeRevocationChecker(RevocationStatus.Good);
            using var verifier = VerifierFactory.Create(_chain.Root.Der, onlineChecks: true, revocationChecker: revocation);
            using var otherKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var forged = Jws.Sign(Jws.Header(_chain.X5c), Jws.TransactionPayload(), otherKey);

            Assert.Equal(VerificationFailure.InvalidSignature, Assert.Throws<VerificationException>(() => verifier.Verify(forged)).Reason);
            Assert.Equal(0, revocation.Calls);
        }

        [Fact]
        public void OnlineChecks_RevokedChainWithInvalidSignature_IsInvalidSignature()
        {
            var revocation = new FakeRevocationChecker(RevocationStatus.Revoked);
            using var verifier = VerifierFactory.Create(_chain.Root.Der, onlineChecks: true, revocationChecker: revocation);
            using var otherKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var forged = Jws.Sign(Jws.Header(_chain.X5c), Jws.TransactionPayload(), otherKey);

            Assert.Equal(VerificationFailure.InvalidSignature, Assert.Throws<VerificationException>(() => verifier.Verify(forged)).Reason);
            Assert.Equal(0, revocation.Calls);
        }

        [Fact]
        public void OnlineChecks_ValidSignature_ChecksRevocationOnceThenUsesTheCache()
        {
            var revocation = new FakeRevocationChecker(RevocationStatus.Good);
            using var verifier = VerifierFactory.Create(_chain.Root.Der, onlineChecks: true, revocationChecker: revocation);

            verifier.Verify(_chain.Sign(Jws.TransactionPayload()));
            Assert.Equal(1, revocation.Calls);

            verifier.Verify(_chain.Sign(Jws.TransactionPayload()));
            Assert.Equal(1, revocation.Calls);
        }

        [Fact]
        public void OfflineChecks_NeverCallTheRevocationChecker()
        {
            var revocation = new FakeRevocationChecker(RevocationStatus.Revoked);
            using var verifier = VerifierFactory.Create(_chain.Root.Der, onlineChecks: false, revocationChecker: revocation);

            verifier.Verify(_chain.Sign(Jws.TransactionPayload()));

            Assert.Equal(0, revocation.Calls);
        }

        [Fact]
        public void RevocationCache_IsBounded()
        {
            var revocation = new FakeRevocationChecker(RevocationStatus.Good);
            var time = new FakeTimeProvider(TestPki.Now);
            using var verifier = VerifierFactory.Create(_chain.Root.Der, onlineChecks: true, revocationChecker: revocation, timeProvider: time);

            for (var i = 0; i < CertificateChainVerifier.MaxCacheSize + 5; i++)
            {
                using var leaf = TestPki.Issue(TestPki.LeafSpec(), _chain.Intermediate);
                var x5c = new[] { leaf.Base64, _chain.Intermediate.Base64, _chain.Root.Base64 };
                verifier.Verify(Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), leaf.Key));
            }

            Assert.True(verifier.ChainVerifier.RevocationCacheCount <= CertificateChainVerifier.MaxCacheSize);
        }

        [Fact]
        public void PlatformChecker_CertificatesWithoutRevocationInformation_AreNotReportedGood()
        {
            // The generated test certificates have no OCSP or CRL endpoints, so no platform can confirm their status.
            // This exercises X509Chain with the custom root trust offline; the exact flags are platform dependent.
            using var verifier = VerifierFactory.Create(_chain.Root.Der, onlineChecks: true, revocationChecker: new X509ChainRevocationChecker(), timeProvider: TimeProvider.System);

            var exception = Assert.Throws<VerificationException>(() => verifier.Verify(_chain.Sign(Jws.TransactionPayload())));

            Assert.Equal(VerificationFailure.RevocationCheckFailed, exception.Reason);
        }
    }
}
