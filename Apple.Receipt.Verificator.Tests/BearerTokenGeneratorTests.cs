#nullable enable

using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Services.Internal;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    public class BearerTokenGeneratorTests : IDisposable
    {
        private const string IssuerId = "57246542-96fe-1a63-e053-0824d011072a";
        private const string KeyId = "2X9R4HXF34";
        private const string BundleId = "com.example.testbundleid";

        private static readonly DateTimeOffset Start = new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

        private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        public void Dispose() => _key.Dispose();

        private static AppleReceiptVerificationSettings Options(string privateKey) => new AppleReceiptVerificationSettings
        {
            IssuerId = IssuerId,
            KeyId = KeyId,
            BundleId = BundleId,
            PrivateKey = privateKey
        };

        private string Pem => _key.ExportPkcs8PrivateKeyPem();

        private static (JsonElement Header, JsonElement Payload, byte[] SigningInput, byte[] Signature) Decode(string token)
        {
            var parts = token.Split('.');
            Assert.Equal(3, parts.Length);
            var header = JsonDocument.Parse(Jws.Decode(parts[0])).RootElement.Clone();
            var payload = JsonDocument.Parse(Jws.Decode(parts[1])).RootElement.Clone();
            return (header, payload, Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]), Jws.Decode(parts[2]));
        }

        [Fact]
        public void Token_HasAppleHeaderClaimsAndValidSignature()
        {
            var time = new FakeTimeProvider(Start);
            using var generator = new BearerTokenGenerator(Options(Pem), time);

            var (header, payload, signingInput, signature) = Decode(generator.GetToken());

            Assert.Equal(new[] { "alg", "kid", "typ" }, header.EnumerateObject().Select(p => p.Name).ToArray());
            Assert.Equal("ES256", header.GetProperty("alg").GetString());
            Assert.Equal(KeyId, header.GetProperty("kid").GetString());
            Assert.Equal("JWT", header.GetProperty("typ").GetString());

            Assert.Equal(new[] { "iss", "iat", "exp", "aud", "bid" }, payload.EnumerateObject().Select(p => p.Name).ToArray());
            Assert.Equal(IssuerId, payload.GetProperty("iss").GetString());
            Assert.Equal(Start.ToUnixTimeSeconds(), payload.GetProperty("iat").GetInt64());
            Assert.Equal(Start.AddMinutes(5).ToUnixTimeSeconds(), payload.GetProperty("exp").GetInt64());
            Assert.Equal("appstoreconnect-v1", payload.GetProperty("aud").GetString());
            Assert.Equal(BundleId, payload.GetProperty("bid").GetString());

            Assert.Equal(64, signature.Length);
            Assert.True(_key.VerifyData(signingInput, signature, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
        }

        [Fact]
        public void Token_IsNewOnEveryCall()
        {
            var time = new FakeTimeProvider(Start);
            using var generator = new BearerTokenGenerator(Options(Pem), time);

            var first = generator.GetToken();
            var second = generator.GetToken();
            time.Advance(TimeSpan.FromSeconds(1));
            var third = generator.GetToken();

            Assert.NotEqual(first, second);
            Assert.Equal(Start.ToUnixTimeSeconds(), Decode(second).Payload.GetProperty("iat").GetInt64());
            Assert.Equal(Start.AddSeconds(1).ToUnixTimeSeconds(), Decode(third).Payload.GetProperty("iat").GetInt64());
            Assert.Equal(Start.AddSeconds(1).AddMinutes(5).ToUnixTimeSeconds(), Decode(third).Payload.GetProperty("exp").GetInt64());
        }

        [Fact]
        public void Token_LifetimeIsConfigurableUpToSixtyMinutes()
        {
            var options = Options(Pem);
            options.TokenLifetime = TimeSpan.FromMinutes(60);
            using var generator = new BearerTokenGenerator(options, new FakeTimeProvider(Start));

            var payload = Decode(generator.GetToken()).Payload;

            Assert.Equal(3600, payload.GetProperty("exp").GetInt64() - payload.GetProperty("iat").GetInt64());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(61)]
        public void Token_LifetimeOutOfRange_IsRejected(int minutes)
        {
            var options = Options(Pem);
            options.TokenLifetime = TimeSpan.FromMinutes(minutes);

            Assert.Contains("TokenLifetime", Assert.Throws<ArgumentException>(() => new BearerTokenGenerator(options)).Message);
        }

        [Fact]
        public void ConcurrentCalls_ReturnValidDistinctTokens()
        {
            using var generator = new BearerTokenGenerator(Options(Pem), new FakeTimeProvider(Start));

            var tokens = new string[100];
            Parallel.For(0, tokens.Length, i => tokens[i] = generator.GetToken());

            Assert.Equal(tokens.Length, tokens.Distinct().Count());
            foreach (var token in tokens)
            {
                var (_, _, signingInput, signature) = Decode(token);
                Assert.True(_key.VerifyData(signingInput, signature, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
            }
        }

        [Fact]
        public void P384Key_IsRejected()
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP384);
            var pem = key.ExportPkcs8PrivateKeyPem();

            var exception = Assert.Throws<ArgumentException>(() => new BearerTokenGenerator(Options(pem)));

            Assert.Contains("P-256", exception.Message);
            AssertKeyNotLeaked(pem, exception);
        }

        [Fact]
        public void Secp256k1Key_IsRejected()
        {
            ECDsa key;
            try
            {
                key = ECDsa.Create(ECCurve.CreateFromValue("1.3.132.0.10"));
                key.ExportParameters(false);
            }
            catch (Exception exception) when (exception is PlatformNotSupportedException || exception is CryptographicException)
            {
                // Curve not available on this platform; nothing to test.
                return;
            }

            using (key)
            {
                var pem = key.ExportPkcs8PrivateKeyPem();
                var exception = Assert.Throws<ArgumentException>(() => new BearerTokenGenerator(Options(pem)));
                AssertKeyNotLeaked(pem, exception);
            }
        }

        [Fact]
        public void RsaKey_IsRejected()
        {
            using var rsa = RSA.Create(2048);
            var pem = rsa.ExportPkcs8PrivateKeyPem();

            var exception = Assert.Throws<ArgumentException>(() => new BearerTokenGenerator(Options(pem)));

            AssertKeyNotLeaked(pem, exception);
        }

        [Fact]
        public void EncryptedPkcs8Key_IsRejected()
        {
            var pem = _key.ExportEncryptedPkcs8PrivateKeyPem("password".AsSpan(), new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 1000));

            var exception = Assert.Throws<ArgumentException>(() => new BearerTokenGenerator(Options(pem)));

            AssertKeyNotLeaked(pem, exception);
        }

        [Fact]
        public void Sec1EcPrivateKey_IsRejected()
        {
            var pem = _key.ExportECPrivateKeyPem();

            var exception = Assert.Throws<ArgumentException>(() => new BearerTokenGenerator(Options(pem)));

            AssertKeyNotLeaked(pem, exception);
        }

        [Fact]
        public void PublicKey_IsRejected()
        {
            var pem = _key.ExportSubjectPublicKeyInfoPem();

            Assert.Throws<ArgumentException>(() => new BearerTokenGenerator(Options(pem)));
        }

        [Theory]
        [InlineData("not a key")]
        [InlineData("-----BEGIN PRIVATE KEY-----\n!!!!\n-----END PRIVATE KEY-----")]
        [InlineData("-----BEGIN PRIVATE KEY-----\nMIGHAgEAMBMGByqGSM49AgEGCCqGSM49\n-----END PRIVATE KEY-----")]
        [InlineData("-----BEGIN PRIVATE KEY-----\nYWJjZGVmZ2hpamtsbW5vcHFyc3R1dnd4eXo=\n-----END PRIVATE KEY-----")]
        public void MalformedPem_IsRejected(string pem)
        {
            var exception = Assert.Throws<ArgumentException>(() => new BearerTokenGenerator(Options(pem)));

            AssertKeyNotLeaked(pem, exception);
        }

        [Fact]
        public void TruncatedKey_IsRejectedWithoutLeakingIt()
        {
            var pem = Pem;
            var lines = pem.Split('\n');
            var truncated = string.Join("\n", lines.Take(2).Concat(lines.Skip(lines.Length - 1)));

            var exception = Assert.Throws<ArgumentException>(() => new BearerTokenGenerator(Options(truncated)));

            AssertKeyNotLeaked(pem, exception);
        }

        [Fact]
        public void MissingOptions_AreAllReported()
        {
            var exception = Assert.Throws<ArgumentException>(() => new BearerTokenGenerator(new AppleReceiptVerificationSettings()));

            Assert.Contains("IssuerId", exception.Message);
            Assert.Contains("KeyId", exception.Message);
            Assert.Contains("BundleId", exception.Message);
            Assert.Contains("PrivateKey", exception.Message);
            Assert.Throws<ArgumentNullException>(() => new BearerTokenGenerator(null!));
        }

        [Fact]
        public void DisposedGenerator_Throws()
        {
            var generator = new BearerTokenGenerator(Options(Pem));
            generator.Dispose();

            Assert.Throws<ObjectDisposedException>(() => generator.GetToken());
        }

        private static void AssertKeyNotLeaked(string pem, Exception exception)
        {
            var text = exception.ToString();
            var body = string.Concat(pem.Split('\n').Where(line => !line.StartsWith("-----", StringComparison.Ordinal))).Trim();
            Assert.Null(exception.InnerException);
            for (var i = 0; i + 12 <= body.Length; i += 4)
            {
                Assert.DoesNotContain(body.Substring(i, 12), text);
            }
        }
    }
}
