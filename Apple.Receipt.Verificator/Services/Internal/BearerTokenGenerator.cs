#nullable enable

using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Apple.Receipt.Verificator.Models;

namespace Apple.Receipt.Verificator.Services.Internal
{
    /// <summary>
    /// Creates a new ES256-signed JSON Web Token for each App Store Server API request. Thread-safe.
    /// </summary>
    internal sealed class BearerTokenGenerator : IDisposable
    {
        /// <summary>The audience Apple requires for App Store Server API tokens.</summary>
        public const string Audience = "appstoreconnect-v1";

        private const string PrivateKeyPemLabel = "PRIVATE KEY";
        private const string P256Oid = "1.2.840.10045.3.1.7";

        private readonly ECDsa _key;
        private readonly TimeProvider _timeProvider;
        private readonly string _issuerId;
        private readonly string _keyId;
        private readonly string _bundleId;
        private readonly TimeSpan _lifetime;
        private readonly object _sync = new object();

        private bool _disposed;

        /// <summary>
        /// Creates a generator. Throws <see cref="ArgumentException"/> when the options are incomplete or the private key is not a P-256 key in PKCS#8 PEM format.
        /// </summary>
        public BearerTokenGenerator(AppleReceiptVerificationSettings options, TimeProvider? timeProvider = null)
        {
            if (options is null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            AppleReceiptVerificationSettings.ThrowIfInvalid(options.GetBearerTokenErrors());

            _issuerId = options.IssuerId!;
            _keyId = options.KeyId!;
            _bundleId = options.BundleId!;
            _lifetime = options.TokenLifetime;
            _timeProvider = timeProvider ?? TimeProvider.System;
            _key = ImportPrivateKey(options.PrivateKey!);
        }

        /// <summary>Returns a newly signed token. Apple requires a new token for each request.</summary>
        public string GetToken()
        {
            lock (_sync)
            {
                if (_disposed)
                {
                    throw new ObjectDisposedException(nameof(BearerTokenGenerator));
                }

                var issuedAt = _timeProvider.GetUtcNow().ToUnixTimeSeconds();
                return CreateToken(issuedAt, issuedAt + (long)_lifetime.TotalSeconds);
            }
        }

        private string CreateToken(long issuedAt, long expiresAt)
        {
            var header = WriteJson(writer =>
            {
                writer.WriteString("alg", "ES256");
                writer.WriteString("kid", _keyId);
                writer.WriteString("typ", "JWT");
            });
            var payload = WriteJson(writer =>
            {
                writer.WriteString("iss", _issuerId);
                writer.WriteNumber("iat", issuedAt);
                writer.WriteNumber("exp", expiresAt);
                writer.WriteString("aud", Audience);
                writer.WriteString("bid", _bundleId);
            });
            var signingInput = Base64Url.Encode(header) + "." + Base64Url.Encode(payload);
            var signature = _key.SignData(Encoding.ASCII.GetBytes(signingInput), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
            return signingInput + "." + Base64Url.Encode(signature);
        }

        private static byte[] WriteJson(Action<Utf8JsonWriter> writeProperties)
        {
            using var buffer = new MemoryStream();
            using (var writer = new Utf8JsonWriter(buffer))
            {
                writer.WriteStartObject();
                writeProperties(writer);
                writer.WriteEndObject();
            }

            return buffer.ToArray();
        }

        private static ECDsa ImportPrivateKey(string pem)
        {
            // Messages deliberately never include any part of the key, and inner exceptions are not attached.
            if (!PemEncoding.TryFind(pem, out var fields) || !pem.AsSpan()[fields.Label].SequenceEqual(PrivateKeyPemLabel.AsSpan()))
            {
                throw new ArgumentException($"{nameof(AppleReceiptVerificationSettings.PrivateKey)} must be an unencrypted PKCS#8 PEM key (BEGIN PRIVATE KEY), as downloaded from App Store Connect.", "options");
            }

            var der = new byte[fields.DecodedDataLength];
            var key = ECDsa.Create();
            try
            {
                if (!Convert.TryFromBase64Chars(pem.AsSpan()[fields.Base64Data], der, out var written))
                {
                    throw new FormatException();
                }

                key.ImportPkcs8PrivateKey(der.AsSpan(0, written), out var read);
                if (read != written)
                {
                    throw new FormatException();
                }
            }
            catch (Exception exception) when (exception is CryptographicException || exception is FormatException)
            {
                key.Dispose();
                throw new ArgumentException($"{nameof(AppleReceiptVerificationSettings.PrivateKey)} is not a valid EC private key.", "options");
            }
            finally
            {
                CryptographicOperations.ZeroMemory(der);
            }

            if (!IsP256(key))
            {
                key.Dispose();
                throw new ArgumentException($"{nameof(AppleReceiptVerificationSettings.PrivateKey)} must be a P-256 (ES256) key.", "options");
            }

            return key;
        }

        private static bool IsP256(ECDsa key)
        {
            try
            {
                return key.KeySize == 256 && key.ExportParameters(false).Curve.Oid?.Value == P256Oid;
            }
            catch (CryptographicException)
            {
                return false;
            }
        }

        /// <summary>Releases the private key.</summary>
        public void Dispose()
        {
            lock (_sync)
            {
                if (!_disposed)
                {
                    _disposed = true;
                    _key.Dispose();
                }
            }
        }
    }
}
