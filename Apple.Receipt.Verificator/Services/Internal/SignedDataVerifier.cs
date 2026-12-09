#nullable enable

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Apple.Receipt.Models.AppStoreServer;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Models.AppStoreServer;

namespace Apple.Receipt.Verificator.Services.Internal
{
    /// <summary>
    /// Verifies data signed by the App Store (JWS in compact serialization): ES256 signature, x5c certificate chain to a trusted
    /// Apple root, Apple marker extensions and, optionally, online revocation status; then the app and environment checks of
    /// Apple's App Store Server Library. Thread-safe.
    /// </summary>
    internal sealed class SignedDataVerifier : IDisposable
    {
        /// <summary>Longest signed data string accepted, in characters.</summary>
        public const int MaxSignedDataLength = 256 * 1024;

        private const int MaxHeaderLength = 64 * 1024;
        private const int MaxJsonDepth = 32;
        private const string Es256 = "ES256";

        private static readonly UTF8Encoding StrictUtf8 = new UTF8Encoding(false, true);
        private static readonly JsonDocumentOptions JsonOptions = new JsonDocumentOptions { MaxDepth = MaxJsonDepth };

        private readonly CertificateChainVerifier _chainVerifier;
        private readonly TimeProvider _timeProvider;

        /// <summary>
        /// Creates a verifier from validated options. Throws <see cref="ArgumentException"/> when the options are unusable.
        /// </summary>
        public SignedDataVerifier(AppleReceiptVerificationSettings options, TimeProvider? timeProvider = null)
            : this(options, timeProvider ?? TimeProvider.System, new X509ChainRevocationChecker())
        {
        }

        internal SignedDataVerifier(AppleReceiptVerificationSettings options, TimeProvider timeProvider, IRevocationChecker revocationChecker)
        {
            if (options is null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            AppleReceiptVerificationSettings.ThrowIfInvalid(options.GetSignedDataVerificationErrors());

            _timeProvider = timeProvider;
            OnlineChecksEnabled = options.EnableOnlineChecks;
            ClaimValidator = new PayloadClaimValidator(options.BundleId!, options.VerificationType, options.AppAppleId);

            var roots = options.TrustedRootCertificates.Count > 0
                ? options.TrustedRootCertificates
                : new[] { AppleRootCertificates.GetAppleRootCaG3() };
            _chainVerifier = new CertificateChainVerifier(roots, revocationChecker, timeProvider);
        }

        /// <summary>Validator for the bundle ID, app Apple ID and environment, configured from the same options.</summary>
        internal PayloadClaimValidator ClaimValidator { get; }

        /// <summary>Whether revocation is checked online and the chain validated at the current time.</summary>
        public bool OnlineChecksEnabled { get; }

        internal CertificateChainVerifier ChainVerifier => _chainVerifier;

        /// <summary>Verifies the JWS format, certificate chain and signature and returns header and payload; checks no app or environment values.</summary>
        internal VerifiedSignedData Verify(string? signedData)
        {
            if (string.IsNullOrEmpty(signedData))
            {
                throw new VerificationException(VerificationFailure.InvalidFormat, "The signed data is empty.");
            }

            if (signedData!.Length > MaxSignedDataLength)
            {
                throw new VerificationException(VerificationFailure.InputTooLarge);
            }

            var firstDot = signedData.IndexOf('.');
            var secondDot = firstDot < 0 ? -1 : signedData.IndexOf('.', firstDot + 1);
            if (firstDot <= 0 || secondDot < 0 || secondDot == firstDot + 1 || signedData.IndexOf('.', secondDot + 1) >= 0)
            {
                throw new VerificationException(VerificationFailure.InvalidFormat, "The signed data is not a compact JWS.");
            }

            if (firstDot > MaxHeaderLength)
            {
                throw new VerificationException(VerificationFailure.InputTooLarge, "The JWS header is too large.");
            }

            var headerSegment = signedData.AsSpan(0, firstDot);
            var payloadSegment = signedData.AsSpan(firstDot + 1, secondDot - firstDot - 1);
            var signatureSegment = signedData.AsSpan(secondDot + 1);

            // Structure first: all three segments must be base64url, header and payload JSON objects.
            var signature = Base64Url.TryDecode(signatureSegment)
                ?? throw new VerificationException(VerificationFailure.InvalidFormat, "The JWS signature is not base64url.");
            using var headerDocument = ParseJsonObject(headerSegment, "header");
            var header = headerDocument.RootElement;
            if (HasDuplicateProperties(header))
            {
                throw new VerificationException(VerificationFailure.InvalidFormat, "The JWS header contains duplicate properties.");
            }

            var payloadBytes = Base64Url.TryDecode(payloadSegment)
                ?? throw new VerificationException(VerificationFailure.InvalidFormat, "The JWS payload is not base64url.");
            using var payloadDocument = ParseJson(payloadBytes, "payload");
            var payload = payloadDocument.RootElement;
            if (HasDuplicateProperties(payload))
            {
                throw new VerificationException(VerificationFailure.InvalidPayload, "The payload contains duplicate properties.");
            }

            if (!header.TryGetProperty("alg", out var algorithm) || algorithm.ValueKind != JsonValueKind.String || algorithm.GetString() != Es256)
            {
                throw new VerificationException(VerificationFailure.UnsupportedAlgorithm, "Only ES256 is accepted.");
            }

            if (header.TryGetProperty("crit", out _))
            {
                throw new VerificationException(VerificationFailure.UnsupportedAlgorithm, "Critical header parameters are not supported.");
            }

            var x5c = ReadCertificateChain(header);
            var validationTime = OnlineChecksEnabled ? _timeProvider.GetUtcNow() : GetSigningTime(payload) ?? _timeProvider.GetUtcNow();

            // The signature is checked before the online revocation check, so forged data causes no network requests.
            _chainVerifier.Verify(x5c, validationTime, OnlineChecksEnabled, leafKey =>
            {
                if (signature.Length != 64)
                {
                    throw new VerificationException(VerificationFailure.InvalidSignature, "The signature is not a 64-byte ES256 signature.");
                }

                var signingInput = Encoding.ASCII.GetBytes(signedData, 0, secondDot);
                if (!leafKey.VerifyData(signingInput, signature, HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
                {
                    throw new VerificationException(VerificationFailure.InvalidSignature, "The signature does not match the leaf certificate.");
                }
            }).Dispose();

            return new VerifiedSignedData(header.Clone(), payload.Clone(), payloadBytes, validationTime);
        }

        /// <summary>Verifies like <see cref="Verify(string?)"/>, then validates <paramref name="claims"/> on the top-level payload object.</summary>
        internal VerifiedSignedData Verify(string? signedData, PayloadClaims claims, string environmentProperty = PayloadClaimValidator.EnvironmentProperty)
        {
            var verified = Verify(signedData);
            ClaimValidator.Validate(verified.Payload, claims, environmentProperty);
            return verified;
        }

        public JWSTransactionDecodedPayload VerifyAndDecodeTransaction(string signedTransaction)
        {
            var transaction = Decode<JWSTransactionDecodedPayload>(signedTransaction);
            ClaimValidator.ValidateBundleId(transaction.BundleId);
            ClaimValidator.ValidateEnvironment(transaction.RawEnvironment);
            return transaction;
        }

        public JWSRenewalInfoDecodedPayload VerifyAndDecodeRenewalInfo(string signedRenewalInfo)
        {
            // Renewal information carries no bundle ID or app Apple ID; Apple's libraries check only the environment.
            var renewalInfo = Decode<JWSRenewalInfoDecodedPayload>(signedRenewalInfo);
            ClaimValidator.ValidateEnvironment(renewalInfo.RawEnvironment);
            return renewalInfo;
        }

        /// <summary>
        /// Checks the bundle ID, app Apple ID (production only) and environment of whichever of <c>data</c>, <c>summary</c>,
        /// <c>externalPurchaseToken</c>, <c>appData</c> or <c>unclaimInfo</c> the notification contains. Nested signed strings are not verified by this call.
        /// </summary>
        public ResponseBodyV2DecodedPayload VerifyAndDecodeNotification(string signedPayload)
        {
            var notification = Decode<ResponseBodyV2DecodedPayload>(signedPayload);
            string? bundleId;
            long? appAppleId;
            string? environment;
            if (notification.Data is not null)
            {
                bundleId = notification.Data.BundleId;
                appAppleId = notification.Data.AppAppleId;
                environment = notification.Data.RawEnvironment;
            }
            else if (notification.Summary is not null)
            {
                bundleId = notification.Summary.BundleId;
                appAppleId = notification.Summary.AppAppleId;
                environment = notification.Summary.RawEnvironment;
            }
            else if (notification.ExternalPurchaseToken is not null)
            {
                // External purchase tokens have no environment field; sandbox token IDs start with "SANDBOX".
                bundleId = notification.ExternalPurchaseToken.BundleId;
                appAppleId = notification.ExternalPurchaseToken.AppAppleId;
                var externalPurchaseId = notification.ExternalPurchaseToken.ExternalPurchaseId;
                environment = externalPurchaseId is not null && externalPurchaseId.StartsWith("SANDBOX", StringComparison.Ordinal)
                    ? PayloadClaimValidator.ToJsonValue(AppleReceiptVerificationType.Sandbox)
                    : PayloadClaimValidator.ToJsonValue(AppleReceiptVerificationType.Production);
            }
            else if (notification.AppData is not null)
            {
                bundleId = notification.AppData.BundleId;
                appAppleId = notification.AppData.AppAppleId;
                environment = notification.AppData.RawEnvironment;
            }
            else if (notification.UnclaimInfo is not null)
            {
                bundleId = notification.UnclaimInfo.BundleId;
                appAppleId = notification.UnclaimInfo.AppAppleId;
                environment = notification.UnclaimInfo.RawEnvironment;
            }
            else
            {
                throw new VerificationException(VerificationFailure.InvalidAppIdentifier, "The notification contains none of data, summary, externalPurchaseToken, appData or unclaimInfo.");
            }

            ClaimValidator.ValidateBundleId(bundleId);
            ClaimValidator.ValidateAppAppleId(appAppleId);
            ClaimValidator.ValidateEnvironment(environment);
            return notification;
        }

        public JWSAppTransactionDecodedPayload VerifyAndDecodeAppTransaction(string signedAppTransaction)
        {
            var appTransaction = Decode<JWSAppTransactionDecodedPayload>(signedAppTransaction);
            ClaimValidator.ValidateBundleId(appTransaction.BundleId);
            ClaimValidator.ValidateAppAppleId(appTransaction.AppAppleId);
            ClaimValidator.ValidateEnvironment(appTransaction.RawReceiptType);
            return appTransaction;
        }

        /// <summary>Verifies and decodes <see cref="NotificationData.SignedTransactionInfo"/>; null when it is absent.</summary>
        public JWSTransactionDecodedPayload? VerifyAndDecodeTransaction(NotificationData data)
        {
            if (data is null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            return data.SignedTransactionInfo is null ? null : VerifyAndDecodeTransaction(data.SignedTransactionInfo);
        }

        /// <summary>Verifies and decodes <see cref="NotificationData.SignedRenewalInfo"/>; null when it is absent.</summary>
        public JWSRenewalInfoDecodedPayload? VerifyAndDecodeRenewalInfo(NotificationData data)
        {
            if (data is null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            return data.SignedRenewalInfo is null ? null : VerifyAndDecodeRenewalInfo(data.SignedRenewalInfo);
        }

        /// <summary>Verifies and decodes <see cref="NotificationAppData.SignedAppTransactionInfo"/>; null when it is absent.</summary>
        public JWSAppTransactionDecodedPayload? VerifyAndDecodeAppTransaction(NotificationAppData appData)
        {
            if (appData is null)
            {
                throw new ArgumentNullException(nameof(appData));
            }

            return appData.SignedAppTransactionInfo is null ? null : VerifyAndDecodeAppTransaction(appData.SignedAppTransactionInfo);
        }

        private T Decode<T>(string? signedData) where T : class
        {
            var verified = Verify(signedData);
            try
            {
                return AppStoreJson.Deserialize<T>(verified.PayloadUtf8.Span);
            }
            catch (JsonException exception)
            {
                throw new VerificationException(VerificationFailure.InvalidPayload, "The payload does not have the expected structure.", exception);
            }
        }

        private static JsonDocument ParseJsonObject(ReadOnlySpan<char> segment, string part)
        {
            var bytes = Base64Url.TryDecode(segment)
                ?? throw new VerificationException(VerificationFailure.InvalidFormat, $"The JWS {part} is not base64url.");
            return ParseJson(bytes, part);
        }

        private static JsonDocument ParseJson(byte[] bytes, string part)
        {
            JsonDocument document;
            try
            {
                // JsonDocument defers UTF-8 validation of string contents, so validate the whole input up front.
                StrictUtf8.GetCharCount(bytes);
                document = JsonDocument.Parse(bytes, JsonOptions);
            }
            catch (Exception exception) when (exception is JsonException || exception is DecoderFallbackException)
            {
                throw new VerificationException(VerificationFailure.InvalidFormat, $"The JWS {part} is not valid JSON.");
            }

            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                document.Dispose();
                throw new VerificationException(VerificationFailure.InvalidFormat, $"The JWS {part} is not a JSON object.");
            }

            return document;
        }

        private static string[] ReadCertificateChain(JsonElement header)
        {
            if (!header.TryGetProperty("x5c", out var x5c) || x5c.ValueKind != JsonValueKind.Array)
            {
                throw new VerificationException(VerificationFailure.MissingCertificateChain, "The JWS header has no x5c certificate chain.");
            }

            var count = x5c.GetArrayLength();
            if (count != CertificateChainVerifier.ExpectedChainLength)
            {
                throw new VerificationException(VerificationFailure.InvalidChainLength, $"Expected {CertificateChainVerifier.ExpectedChainLength} certificates, found {count}.");
            }

            var chain = new string[count];
            var i = 0;
            foreach (var entry in x5c.EnumerateArray())
            {
                if (entry.ValueKind != JsonValueKind.String)
                {
                    throw new VerificationException(VerificationFailure.InvalidCertificate, "An x5c entry is not a string.");
                }

                chain[i++] = entry.GetString()!;
            }

            return chain;
        }

        private static DateTimeOffset? GetSigningTime(JsonElement payload)
        {
            // Apple's libraries use signedDate, or receiptCreationDate for app transactions, and fall back to the current time.
            foreach (var property in new[] { "signedDate", "receiptCreationDate" })
            {
                if (!payload.TryGetProperty(property, out var value) || value.ValueKind == JsonValueKind.Null)
                {
                    continue;
                }

                if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var milliseconds))
                {
                    try
                    {
                        return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
                    }
                    catch (ArgumentOutOfRangeException)
                    {
                    }
                }

                throw new VerificationException(VerificationFailure.InvalidPayload, $"The {property} property is not a valid date.");
            }

            return null;
        }

        private static bool HasDuplicateProperties(JsonElement element)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    var names = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var property in element.EnumerateObject())
                    {
                        if (!names.Add(property.Name) || HasDuplicateProperties(property.Value))
                        {
                            return true;
                        }
                    }

                    return false;
                case JsonValueKind.Array:
                    foreach (var item in element.EnumerateArray())
                    {
                        if (HasDuplicateProperties(item))
                        {
                            return true;
                        }
                    }

                    return false;
                default:
                    return false;
            }
        }

        /// <summary>Releases the trusted root certificates.</summary>
        public void Dispose()
        {
            _chainVerifier.Dispose();
        }
    }
}
