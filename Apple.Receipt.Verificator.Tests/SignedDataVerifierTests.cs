#nullable enable

using System;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Models.AppStoreServer;
using Apple.Receipt.Verificator.Services.Internal;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    public class SignedDataVerifierTests : IDisposable
    {
        private readonly TestChain _chain = TestChain.Create();

        public void Dispose() => _chain.Dispose();

        private SignedDataVerifier Verifier(AppleReceiptVerificationType environment = AppleReceiptVerificationType.Sandbox, long? appAppleId = null) =>
            VerifierFactory.Create(_chain.Root.Der, environment, appAppleId);

        private static VerificationFailure Reject(SignedDataVerifier verifier, string? signedData) =>
            Assert.Throws<VerificationException>(() => verifier.Verify(signedData)).Reason;

        private static string Tamper(string jws, int part, Func<string, string> change)
        {
            var parts = jws.Split('.');
            parts[part] = change(parts[part]);
            return string.Join(".", parts);
        }

        [Fact]
        public void ValidChainAndSignature_ReturnsPayload()
        {
            var payload = Jws.TransactionPayload();
            using var verifier = Verifier();

            var result = verifier.Verify(_chain.Sign(payload));

            Assert.Equal(payload, Encoding.UTF8.GetString(result.PayloadUtf8.Span));
            Assert.Equal(VerifierFactory.BundleId, result.Payload.GetProperty("bundleId").GetString());
            Assert.Equal("ES256", result.Header.GetProperty("alg").GetString());
            Assert.Equal(3, result.Header.GetProperty("x5c").GetArrayLength());
            Assert.Equal(TestPki.SignedDate, result.ValidationTime);
        }

        [Fact]
        public void ValidTransaction_PassesClaimChecks()
        {
            using var verifier = Verifier();

            var result = verifier.Verify(_chain.Sign(Jws.TransactionPayload()), PayloadClaims.BundleId | PayloadClaims.Environment);

            Assert.Equal("Sandbox", result.Payload.GetProperty("environment").GetString());
        }

        [Fact]
        public void PayloadAltered_IsRejected()
        {
            var jws = _chain.Sign(Jws.TransactionPayload(bundleId: "com.example.app"));
            var forged = Tamper(jws, 1, _ => Jws.Encode(Jws.TransactionPayload(bundleId: "com.example.other")));
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidSignature, Reject(verifier, forged));
        }

        [Fact]
        public void HeaderAltered_IsRejected()
        {
            var jws = _chain.Sign(Jws.TransactionPayload());
            var forged = Tamper(jws, 0, _ => Jws.Encode(Jws.Header(_chain.X5c).Replace("{", "{\"kid\":\"x\",")));
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidSignature, Reject(verifier, forged));
        }

        [Fact]
        public void SignatureAltered_IsRejected()
        {
            var jws = _chain.Sign(Jws.TransactionPayload());
            var forged = Tamper(jws, 2, s =>
            {
                var bytes = Jws.Decode(s);
                bytes[10] ^= 0x01;
                return Jws.Encode(bytes);
            });
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidSignature, Reject(verifier, forged));
        }

        [Fact]
        public void SignatureInDerFormat_IsRejected()
        {
            var jws = Jws.Sign(Jws.Header(_chain.X5c), Jws.TransactionPayload(), _chain.Leaf.Key, DSASignatureFormat.Rfc3279DerSequence);
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidSignature, Reject(verifier, jws));
        }

        [Fact]
        public void SignatureMissing_IsRejected()
        {
            var jws = Jws.Unsigned(Jws.Header(_chain.X5c), Jws.TransactionPayload());
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidSignature, Reject(verifier, jws));
        }

        [Fact]
        public void SignatureByOtherKey_IsRejected()
        {
            using var other = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var jws = Jws.Sign(Jws.Header(_chain.X5c), Jws.TransactionPayload(), other);
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidSignature, Reject(verifier, jws));
        }

        [Theory]
        [InlineData("none")]
        [InlineData("HS256")]
        [InlineData("ES384")]
        [InlineData("RS256")]
        [InlineData("es256")]
        [InlineData("")]
        public void AlgorithmOtherThanEs256_IsRejected(string alg)
        {
            var jws = alg == "none"
                ? Jws.Unsigned(Jws.Header(_chain.X5c, alg), Jws.TransactionPayload())
                : Jws.Sign(Jws.Header(_chain.X5c, alg), Jws.TransactionPayload(), _chain.Leaf.Key);
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.UnsupportedAlgorithm, Reject(verifier, jws));
        }

        [Fact]
        public void Hs256SignedWithCertificateAsSecret_IsRejected()
        {
            var headerJson = Jws.Header(_chain.X5c, "HS256");
            var signingInput = Jws.Encode(headerJson) + "." + Jws.Encode(Jws.TransactionPayload());
            using var hmac = new HMACSHA256(_chain.Leaf.Certificate.GetPublicKey());
            var jws = signingInput + "." + Jws.Encode(hmac.ComputeHash(Encoding.ASCII.GetBytes(signingInput)));
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.UnsupportedAlgorithm, Reject(verifier, jws));
        }

        [Theory]
        [InlineData("{\"x5c\":[]}")]
        [InlineData("{\"alg\":256}")]
        [InlineData("{\"alg\":null}")]
        public void AlgorithmMissingOrNotString_IsRejected(string headerJson)
        {
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.UnsupportedAlgorithm, Reject(verifier, Jws.Unsigned(headerJson, Jws.TransactionPayload(), "AAAA")));
        }

        [Fact]
        public void CriticalHeader_IsRejected()
        {
            var header = Jws.Header(_chain.X5c).Replace("{", "{\"crit\":[\"exp\"],");
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.UnsupportedAlgorithm, Reject(verifier, Jws.Sign(header, Jws.TransactionPayload(), _chain.Leaf.Key)));
        }

        [Theory]
        [InlineData("{\"alg\":\"ES256\"}")]
        [InlineData("{\"alg\":\"ES256\",\"x5c\":null}")]
        [InlineData("{\"alg\":\"ES256\",\"x5c\":\"MIIB\"}")]
        [InlineData("{\"alg\":\"ES256\",\"x5cwrong\":[\"a\",\"b\",\"c\"]}")]
        public void MissingX5c_IsRejected(string headerJson)
        {
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.MissingCertificateChain, Reject(verifier, Jws.Sign(headerJson, Jws.TransactionPayload(), _chain.Leaf.Key)));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(4)]
        [InlineData(10)]
        public void X5cWithWrongNumberOfCertificates_IsRejected(int count)
        {
            var x5c = Enumerable.Range(0, count).Select(i => _chain.X5c[Math.Min(i, 2)]).ToArray();
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidChainLength, Reject(verifier, Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), _chain.Leaf.Key)));
        }

        [Theory]
        [InlineData(0, "not base64!")]
        [InlineData(1, "not base64!")]
        [InlineData(2, "not base64!")]
        [InlineData(0, "YWJjMTIz")]
        [InlineData(1, "YWJjMTIz")]
        [InlineData(2, "YWJjMTIz")]
        [InlineData(0, "")]
        public void X5cEntryNotACertificate_IsRejected(int index, string entry)
        {
            var x5c = _chain.X5c;
            x5c[index] = entry;
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidCertificate, Reject(verifier, Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), _chain.Leaf.Key)));
        }

        [Fact]
        public void X5cEntryNotAString_IsRejected()
        {
            var header = $"{{\"alg\":\"ES256\",\"x5c\":[\"{_chain.Leaf.Base64}\",42,\"{_chain.Root.Base64}\"]}}";
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidCertificate, Reject(verifier, Jws.Sign(header, Jws.TransactionPayload(), _chain.Leaf.Key)));
        }

        [Fact]
        public void X5cEntryWithTrailingData_IsRejected()
        {
            var x5c = _chain.X5c;
            x5c[0] = Convert.ToBase64String(_chain.Leaf.Der.Concat(new byte[] { 0 }).ToArray());
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidCertificate, Reject(verifier, Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), _chain.Leaf.Key)));
        }

        [Fact]
        public void X5cEntryAsPem_IsRejected()
        {
            var x5c = _chain.X5c;
            x5c[0] = Convert.ToBase64String(Encoding.ASCII.GetBytes(_chain.Leaf.Certificate.ExportCertificatePem()));
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidCertificate, Reject(verifier, Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), _chain.Leaf.Key)));
        }

        [Fact]
        public void X5cEntryOversized_IsRejectedBeforeDecoding()
        {
            var x5c = _chain.X5c;
            x5c[1] = new string('A', 12 * 1024);
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidCertificate, Reject(verifier, Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), _chain.Leaf.Key)));
        }

        [Fact]
        public void LeafWithoutAppleOid_IsRejected()
        {
            using var chain = TestChain.Create(leaf: spec => spec.MarkerOid = null);
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.MissingAppleExtension, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void LeafWithIntermediateOidInsteadOfLeafOid_IsRejected()
        {
            using var chain = TestChain.Create(leaf: spec => spec.MarkerOid = TestPki.IntermediateOid);
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.MissingAppleExtension, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void IntermediateWithoutAppleOid_IsRejected()
        {
            using var chain = TestChain.Create(intermediate: spec => spec.MarkerOid = null);
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.MissingAppleExtension, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void AttackerOwnCompleteChain_IsRejected()
        {
            // Same subject names and Apple OIDs as the trusted hierarchy, but a different root key.
            using var attacker = TestChain.Create();
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.UntrustedChain, Reject(verifier, attacker.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void AttackerChainPresentingTheTrustedRoot_IsRejected()
        {
            using var attacker = TestChain.Create();
            var x5c = new[] { attacker.Leaf.Base64, attacker.Intermediate.Base64, _chain.Root.Base64 };
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.UntrustedChain, Reject(verifier, Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), attacker.Leaf.Key)));
        }

        [Fact]
        public void IntermediateClaimingTrustedIssuerButSignedByAttacker_IsRejected()
        {
            using var attackerKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            using var intermediate = TestPki.Issue(TestPki.IntermediateSpec(), _chain.Root, issuerKeyOverride: attackerKey);
            using var leaf = TestPki.Issue(TestPki.LeafSpec(), intermediate);
            var x5c = new[] { leaf.Base64, intermediate.Base64, _chain.Root.Base64 };
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.UntrustedChain, Reject(verifier, Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), leaf.Key)));
        }

        [Fact]
        public void TrustedRootAndIntermediateButLeafSignedByUnrelatedKey_IsRejected()
        {
            using var unrelated = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            using var leaf = TestPki.Issue(TestPki.LeafSpec(), _chain.Intermediate, issuerKeyOverride: unrelated);
            var x5c = new[] { leaf.Base64, _chain.Intermediate.Base64, _chain.Root.Base64 };
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidChain, Reject(verifier, Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), leaf.Key)));
        }

        [Fact]
        public void LeafIssuedByAnotherIntermediate_IsRejected()
        {
            using var otherIntermediate = TestPki.Issue(TestPki.IntermediateSpec("CN=Other Intermediate"), _chain.Root);
            using var leaf = TestPki.Issue(TestPki.LeafSpec(), otherIntermediate);
            var x5c = new[] { leaf.Base64, _chain.Intermediate.Base64, _chain.Root.Base64 };
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidChain, Reject(verifier, Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), leaf.Key)));
        }

        [Fact]
        public void LeafAndIntermediateSwapped_IsRejected()
        {
            var x5c = new[] { _chain.Intermediate.Base64, _chain.Leaf.Base64, _chain.Root.Base64 };
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.UntrustedChain, Reject(verifier, Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), _chain.Leaf.Key)));
        }

        [Fact]
        public void LeafPresentedAsIntermediateOfItself_IsRejected()
        {
            // A trusted root's direct child presented twice: the "leaf" lacks the leaf OID and the issuer is not a CA.
            var x5c = new[] { _chain.Intermediate.Base64, _chain.Intermediate.Base64, _chain.Root.Base64 };
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidChain, Reject(verifier, Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), _chain.Intermediate.Key)));
        }

        [Fact]
        public void IntermediateThatIsNotACa_IsRejected()
        {
            using var chain = TestChain.Create(intermediate: spec => spec.CertificateAuthority = false);
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.InvalidChain, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void IntermediateWithoutBasicConstraints_IsRejected()
        {
            using var chain = TestChain.Create(intermediate: spec => spec.CertificateAuthority = null);
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.InvalidChain, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void IntermediateWithoutCertificateSigningKeyUsage_IsRejected()
        {
            using var chain = TestChain.Create(intermediate: spec => spec.KeyUsage = X509KeyUsageFlags.DigitalSignature);
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.InvalidChain, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void LeafWithoutDigitalSignatureKeyUsage_IsRejected()
        {
            using var chain = TestChain.Create(leaf: spec => spec.KeyUsage = X509KeyUsageFlags.KeyEncipherment);
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.InvalidChain, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void LeafWithUnknownCriticalExtension_IsRejected()
        {
            using var chain = TestChain.Create(leaf: spec => spec.ExtraExtensions.Add(new X509Extension(new Oid("1.3.6.1.4.1.99999.1"), new byte[] { 0x05, 0x00 }, true)));
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.InvalidChain, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void IntermediateWithMalformedBasicConstraints_IsRejected()
        {
            // Platforms refuse to create such a certificate, so it is issued with a placeholder extension (2.5.29.99) whose OID
            // is then patched to basicConstraints (2.5.29.19) and re-signed by the trusted root. Depending on the platform the
            // certificate fails to load or its extension fails to decode; both must be reported as an invalid certificate.
            var spec = TestPki.IntermediateSpec();
            spec.CertificateAuthority = null;
            spec.ExtraExtensions.Add(new X509Extension(new Oid("2.5.29.99"), new byte[] { 0x30, 0x03, 0x01, 0x01 }, true));
            using var placeholder = TestPki.Issue(spec, _chain.Root);
            var tbs = TestPki.GetTbsCertificate(placeholder.Der);
            var oid = new byte[] { 0x06, 0x03, 0x55, 0x1D, 0x63 };
            var index = tbs.AsSpan().IndexOf(oid);
            Assert.True(index > 0);
            tbs[index + 4] = 0x13;
            var malformed = TestPki.SignTbsCertificate(tbs, _chain.Root.Key, HashAlgorithmName.SHA384);
            using var leaf = TestPki.Issue(TestPki.LeafSpec(), placeholder);
            var x5c = new[] { leaf.Base64, Convert.ToBase64String(malformed), _chain.Root.Base64 };
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidCertificate, Reject(verifier, Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), leaf.Key)));
        }

        [Fact]
        public void LeafWithP384Key_IsRejected()
        {
            using var chain = TestChain.Create(leaf: spec => spec.Curve = ECCurve.NamedCurves.nistP384);
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.InvalidCertificate, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void P384RootAndIntermediate_AreAccepted()
        {
            using var chain = TestChain.Create(root: spec => spec.Curve = ECCurve.NamedCurves.nistP384, intermediate: spec => spec.Curve = ECCurve.NamedCurves.nistP384);
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            verifier.Verify(chain.Sign(Jws.TransactionPayload()));
        }

        [Fact]
        public void LeafExpiredAtSigningTime_IsRejected()
        {
            using var chain = TestChain.Create(leaf: spec => spec.NotAfter = TestPki.SignedDate.AddSeconds(-1));
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.CertificateExpired, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void LeafNotYetValidAtSigningTime_IsRejected()
        {
            using var chain = TestChain.Create(leaf: spec => spec.NotBefore = TestPki.SignedDate.AddSeconds(1));
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.CertificateNotYetValid, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void IntermediateExpiredAtSigningTime_IsRejected()
        {
            using var chain = TestChain.Create(intermediate: spec => spec.NotAfter = TestPki.SignedDate.AddDays(-1));
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.CertificateExpired, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void RootExpiredAtSigningTime_IsRejected()
        {
            using var chain = TestChain.Create(root: spec => spec.NotAfter = TestPki.SignedDate.AddDays(-1));
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.CertificateExpired, Reject(verifier, chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void LeafValidAtSigningTimeButExpiredNow_PassesWithOnlineChecksOff()
        {
            var signedDate = TestPki.Now.AddDays(-30);
            using var chain = TestChain.Create(leaf: spec => spec.NotAfter = TestPki.Now.AddDays(-1));
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            var result = verifier.Verify(chain.Sign(Jws.TransactionPayload(signedDate: signedDate)));

            Assert.Equal(signedDate, result.ValidationTime);
        }

        [Fact]
        public void LeafValidAtSigningTimeButExpiredNow_IsRejectedWithOnlineChecksOn()
        {
            var revocation = new FakeRevocationChecker(RevocationStatus.Good);
            using var chain = TestChain.Create(leaf: spec => spec.NotAfter = TestPki.Now.AddDays(-1));
            using var verifier = VerifierFactory.Create(chain.Root.Der, onlineChecks: true, revocationChecker: revocation);

            Assert.Equal(VerificationFailure.CertificateExpired, Reject(verifier, chain.Sign(Jws.TransactionPayload(signedDate: TestPki.Now.AddDays(-30)))));
            Assert.Equal(0, revocation.Calls);
        }

        [Fact]
        public void SignedDateMissing_ValidatesAtCurrentTime()
        {
            using var verifier = Verifier();

            var result = verifier.Verify(_chain.Sign("{\"bundleId\":\"com.example.app\",\"environment\":\"Sandbox\"}"));

            Assert.Equal(TestPki.Now, result.ValidationTime);
        }

        [Fact]
        public void SignedDateMissing_AndLeafExpiredNow_IsRejected()
        {
            using var chain = TestChain.Create(leaf: spec => spec.NotAfter = TestPki.Now.AddDays(-1));
            using var verifier = VerifierFactory.Create(chain.Root.Der);

            Assert.Equal(VerificationFailure.CertificateExpired, Reject(verifier, chain.Sign("{\"bundleId\":\"com.example.app\",\"environment\":\"Sandbox\"}")));
        }

        [Fact]
        public void ReceiptCreationDate_IsUsedWhenSignedDateMissing()
        {
            var created = TestPki.Now.AddDays(-10);
            using var verifier = Verifier();

            var result = verifier.Verify(_chain.Sign($"{{\"bundleId\":\"com.example.app\",\"receiptType\":\"Sandbox\",\"receiptCreationDate\":{created.ToUnixTimeMilliseconds()}}}"));

            Assert.Equal(created, result.ValidationTime);
        }

        [Theory]
        [InlineData("\"1672956154000\"")]
        [InlineData("\"notanumber\"")]
        [InlineData("1.5")]
        [InlineData("true")]
        [InlineData("99999999999999999999")]
        [InlineData("-99999999999999999")]
        public void SignedDateMalformed_IsRejected(string value)
        {
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidPayload, Reject(verifier, _chain.Sign($"{{\"bundleId\":\"com.example.app\",\"signedDate\":{value}}}")));
        }

        [Fact]
        public void WrongBundleId_IsRejected()
        {
            using var verifier = Verifier();

            var exception = Assert.Throws<VerificationException>(() => verifier.Verify(_chain.Sign(Jws.TransactionPayload(bundleId: "com.example.other")), PayloadClaims.BundleId | PayloadClaims.Environment));

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, exception.Reason);
        }

        [Fact]
        public void WrongEnvironment_IsRejected()
        {
            using var verifier = Verifier();

            var exception = Assert.Throws<VerificationException>(() => verifier.Verify(_chain.Sign(Jws.TransactionPayload(environment: "Production")), PayloadClaims.BundleId | PayloadClaims.Environment));

            Assert.Equal(VerificationFailure.InvalidEnvironment, exception.Reason);
        }

        [Theory]
        [InlineData("Xcode")]
        [InlineData("LocalTesting")]
        [InlineData("sandbox")]
        public void UnsupportedEnvironmentValue_IsRejected(string environment)
        {
            using var verifier = Verifier();

            var exception = Assert.Throws<VerificationException>(() => verifier.Verify(_chain.Sign(Jws.TransactionPayload(environment: environment)), PayloadClaims.Environment));

            Assert.Equal(VerificationFailure.InvalidEnvironment, exception.Reason);
        }

        [Fact]
        public void ProductionWithoutMatchingAppAppleId_IsRejected()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Production, appAppleId: 1234);
            var claims = PayloadClaims.BundleId | PayloadClaims.AppAppleId | PayloadClaims.Environment;

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Assert.Throws<VerificationException>(() => verifier.Verify(_chain.Sign(Jws.TransactionPayload(environment: "Production", appAppleId: 1235)), claims)).Reason);
            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Assert.Throws<VerificationException>(() => verifier.Verify(_chain.Sign(Jws.TransactionPayload(environment: "Production")), claims)).Reason);
            verifier.Verify(_chain.Sign(Jws.TransactionPayload(environment: "Production", appAppleId: 1234)), claims);
        }

        [Fact]
        public void SandboxIgnoresAppAppleId()
        {
            using var verifier = Verifier(AppleReceiptVerificationType.Sandbox, appAppleId: 1234);

            verifier.Verify(_chain.Sign(Jws.TransactionPayload(appAppleId: 999)), PayloadClaims.BundleId | PayloadClaims.AppAppleId | PayloadClaims.Environment);
        }

        [Fact]
        public void AppTransaction_UsesReceiptTypeAsEnvironment()
        {
            var created = TestPki.Now.AddDays(-1).ToUnixTimeMilliseconds();
            using var verifier = Verifier(AppleReceiptVerificationType.Production, appAppleId: 6400000001);
            var claims = PayloadClaims.BundleId | PayloadClaims.AppAppleId | PayloadClaims.Environment;

            verifier.Verify(_chain.Sign($"{{\"receiptType\":\"Production\",\"appAppleId\":6400000001,\"bundleId\":\"com.example.app\",\"receiptCreationDate\":{created}}}"), claims, PayloadClaimValidator.ReceiptTypeProperty);
            var exception = Assert.Throws<VerificationException>(() => verifier.Verify(_chain.Sign($"{{\"receiptType\":\"Sandbox\",\"appAppleId\":6400000001,\"bundleId\":\"com.example.app\",\"receiptCreationDate\":{created}}}"), claims, PayloadClaimValidator.ReceiptTypeProperty));
            Assert.Equal(VerificationFailure.InvalidEnvironment, exception.Reason);
        }

        [Fact]
        public void NestedNotificationData_CanBeValidated()
        {
            using var verifier = Verifier();
            var date = TestPki.SignedDate.ToUnixTimeMilliseconds();

            var ok = verifier.Verify(_chain.Sign($"{{\"notificationType\":\"TEST\",\"data\":{{\"bundleId\":\"com.example.app\",\"environment\":\"Sandbox\"}},\"signedDate\":{date}}}"));
            verifier.ClaimValidator.Validate(ok.Payload.GetProperty("data"), PayloadClaims.BundleId | PayloadClaims.AppAppleId | PayloadClaims.Environment);

            var wrong = verifier.Verify(_chain.Sign($"{{\"notificationType\":\"TEST\",\"data\":{{\"bundleId\":\"com.example.other\",\"environment\":\"Sandbox\"}},\"signedDate\":{date}}}"));
            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Assert.Throws<VerificationException>(() => verifier.ClaimValidator.Validate(wrong.Payload.GetProperty("data"), PayloadClaims.BundleId | PayloadClaims.Environment)).Reason);
        }

        [Fact]
        public void OversizedInput_IsRejected()
        {
            var payload = "{\"bundleId\":\"com.example.app\",\"padding\":\"" + new string('x', SignedDataVerifier.MaxSignedDataLength) + "\"}";
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InputTooLarge, Reject(verifier, _chain.Sign(payload)));
            Assert.Equal(VerificationFailure.InputTooLarge, Reject(verifier, new string('a', SignedDataVerifier.MaxSignedDataLength + 1)));
        }

        [Fact]
        public void OversizedHeader_IsRejected()
        {
            var header = "{\"alg\":\"ES256\",\"padding\":\"" + new string('x', 70 * 1024) + "\"}";
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InputTooLarge, Reject(verifier, Jws.Unsigned(header, "{}", "AAAA")));
        }

        [Fact]
        public void DeeplyNestedJson_IsRejected()
        {
            var payload = new string('[', 1000) + new string(']', 1000);
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidFormat, Reject(verifier, Jws.Unsigned(Jws.Header(_chain.X5c), payload, "AAAA")));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        [InlineData("abc")]
        [InlineData("a.b")]
        [InlineData("a.b.c")]
        [InlineData("a.b.c.d")]
        [InlineData("...")]
        [InlineData("..c")]
        [InlineData(".b.c")]
        [InlineData("a..c")]
        [InlineData("!!.@@.##")]
        [InlineData("eyJhbGciOiJFUzI1NiJ9.e30=.AAAA")]
        [InlineData(" eyJhbGciOiJFUzI1NiJ9.e30.AAAA")]
        [InlineData("eyJhbGciOiJFUzI1NiJ9.e30.AAAA\n")]
        [InlineData("bnVsbA.e30.AAAA")]
        [InlineData("W10.e30.AAAA")]
        [InlineData("e30.e30.AAAA")]
        [InlineData("eyJ.eyJ.AAAA")]
        [InlineData("абв.e30.AAAA")]
        public void GarbageInput_IsRejectedAsInvalidFormat(string? input)
        {
            using var verifier = Verifier();

            var reason = Reject(verifier, input);

            // "e30" is the empty header {}: well-formed JSON without alg.
            Assert.Equal(input == "e30.e30.AAAA" ? VerificationFailure.UnsupportedAlgorithm : VerificationFailure.InvalidFormat, reason);
        }

        [Theory]
        [InlineData("[]")]
        [InlineData("\"text\"")]
        [InlineData("42")]
        [InlineData("not json")]
        public void PayloadNotAJsonObject_IsRejected(string payload)
        {
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidFormat, Reject(verifier, _chain.Sign(payload)));
        }

        [Fact]
        public void PayloadNotUtf8_IsRejected()
        {
            var jws = Jws.Encode(Jws.Header(_chain.X5c)) + "." + Jws.Encode(new byte[] { 0x7B, 0x22, 0xFF, 0xFE, 0x22, 0x3A, 0x31, 0x7D }) + ".AAAA";
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidFormat, Reject(verifier, jws));
        }

        [Fact]
        public void DuplicateHeaderProperty_IsRejected()
        {
            var header = Jws.Header(_chain.X5c).Replace("{", "{\"alg\":\"none\",");
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidFormat, Reject(verifier, Jws.Sign(header, Jws.TransactionPayload(), _chain.Leaf.Key)));
        }

        [Theory]
        [InlineData("{\"bundleId\":\"com.example.app\",\"bundleId\":\"com.example.other\"}")]
        [InlineData("{\"data\":{\"bundleId\":\"com.example.app\",\"bundleId\":\"com.example.other\"}}")]
        public void DuplicatePayloadProperty_IsRejected(string payload)
        {
            using var verifier = Verifier();

            Assert.Equal(VerificationFailure.InvalidPayload, Reject(verifier, _chain.Sign(payload)));
        }

        [Fact]
        public void PresentedRootIsNotTrusted_ButIntermediateIssuedByTrustedRoot_IsAccepted()
        {
            // Apple's libraries ignore the third x5c certificate for trust decisions; the intermediate must be issued by a configured root.
            using var other = TestChain.Create();
            var x5c = new[] { _chain.Leaf.Base64, _chain.Intermediate.Base64, other.Root.Base64 };
            using var verifier = Verifier();

            verifier.Verify(Jws.Sign(Jws.Header(x5c), Jws.TransactionPayload(), _chain.Leaf.Key));
        }

        [Fact]
        public void SeveralTrustedRoots_AnyIssuingRootIsAccepted()
        {
            using var other = TestChain.Create(rootSubject: "CN=Other Root");
            var options = VerifierFactory.Options(new[] { other.Root.Der, _chain.Root.Der });
            using var verifier = new SignedDataVerifier(options, new FakeTimeProvider(TestPki.Now), new FakeRevocationChecker());

            verifier.Verify(_chain.Sign(Jws.TransactionPayload()));
            verifier.Verify(other.Sign(Jws.TransactionPayload()));
        }

        [Fact]
        public void DefaultTrustedRootIsAppleRootCaG3_TestChainIsUntrusted()
        {
            using var verifier = new SignedDataVerifier(VerifierFactory.Options(null));

            Assert.Equal(VerificationFailure.UntrustedChain, Reject(verifier, _chain.Sign(Jws.TransactionPayload())));
        }

        [Fact]
        public void ConcurrentVerification_IsThreadSafe()
        {
            using var verifier = Verifier();
            var good = _chain.Sign(Jws.TransactionPayload());
            using var attacker = TestChain.Create();
            var bad = attacker.Sign(Jws.TransactionPayload());

            Parallel.For(0, 200, i =>
            {
                if (i % 2 == 0)
                {
                    Assert.Equal(VerifierFactory.BundleId, verifier.Verify(good).Payload.GetProperty("bundleId").GetString());
                }
                else
                {
                    Assert.Equal(VerificationFailure.UntrustedChain, Assert.Throws<VerificationException>(() => verifier.Verify(bad)).Reason);
                }
            });
        }

        [Fact]
        public void ResultIsUsableAfterVerifierIsDisposed()
        {
            VerifiedSignedData result;
            using (var verifier = Verifier())
            {
                result = verifier.Verify(_chain.Sign(Jws.TransactionPayload()));
            }

            Assert.Equal(VerifierFactory.BundleId, result.Payload.GetProperty("bundleId").GetString());
        }

        [Fact]
        public void InvalidOptions_AreRejected()
        {
            Assert.Throws<ArgumentNullException>(() => new SignedDataVerifier(null!));
            var noBundle = VerifierFactory.Options(null, bundleId: " ");
            Assert.Contains("BundleId", Assert.Throws<ArgumentException>(() => new SignedDataVerifier(noBundle)).Message);
            var productionWithoutAppId = VerifierFactory.Options(null, AppleReceiptVerificationType.Production);
            Assert.Contains("AppAppleId", Assert.Throws<ArgumentException>(() => new SignedDataVerifier(productionWithoutAppId)).Message);
            var badRoot = VerifierFactory.Options(new[] { new byte[] { 0, 1, 2 } });
            Assert.Throws<ArgumentException>(() => new SignedDataVerifier(badRoot));
            var emptyRoot = VerifierFactory.Options(new[] { Array.Empty<byte>() });
            Assert.Throws<ArgumentException>(() => new SignedDataVerifier(emptyRoot));
        }
    }
}
