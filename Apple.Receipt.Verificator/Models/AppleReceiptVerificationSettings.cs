using System;
using System.Collections.Generic;

namespace Apple.Receipt.Verificator.Models
{
    /// <summary>
    /// Settings for purchase verification.
    /// </summary>
    public class AppleReceiptVerificationSettings
    {
        // Shared

        /// <summary>The App Store environment: where receipts and API requests are sent, and where signed data must come from.</summary>
        public AppleReceiptVerificationType VerificationType { get; set; }

        // verifyReceipt (deprecated)

        /// <summary>verifyReceipt (deprecated by Apple): the app's shared secret.</summary>
        public string? VerifyReceiptSharedSecret { get; set; }

        /// <summary>verifyReceipt (deprecated by Apple): bundle IDs a receipt may belong to.</summary>
        public ICollection<string> AllowedBundleIds { get; set; }

        /// <summary>verifyReceipt (deprecated by Apple): <see cref="ProductionUrl"/> or <see cref="SandboxUrl"/>, chosen by <see cref="VerificationType"/>.</summary>
        public string VerifyUrl => VerificationType == AppleReceiptVerificationType.Production
            ? ProductionUrl
            : SandboxUrl;

        /// <summary>verifyReceipt (deprecated by Apple): the production endpoint.</summary>
        public string ProductionUrl { get; set; } = "https://buy.itunes.apple.com/verifyReceipt";

        /// <summary>verifyReceipt (deprecated by Apple): the sandbox endpoint.</summary>
        public string SandboxUrl { get; set; } = "https://sandbox.itunes.apple.com/verifyReceipt";

        // App Store Server API

        /// <summary>Default bearer token lifetime, the same value Apple's App Store Server Library uses.</summary>
        public static readonly TimeSpan DefaultTokenLifetime = TimeSpan.FromMinutes(5);

        /// <summary>Maximum bearer token lifetime accepted by Apple.</summary>
        public static readonly TimeSpan MaxTokenLifetime = TimeSpan.FromMinutes(60);

        /// <summary>The App Store Server API host for the production environment.</summary>
        public static readonly Uri ProductionApiBaseAddress = new Uri("https://api.storekit.apple.com/");

        /// <summary>The App Store Server API host for the sandbox environment.</summary>
        public static readonly Uri SandboxApiBaseAddress = new Uri("https://api.storekit-sandbox.apple.com/");

        /// <summary>App Store Server API: your issuer ID, shown on the App Store Connect Keys page.</summary>
        public string? IssuerId { get; set; }

        /// <summary>App Store Server API: ID of the private key from App Store Connect.</summary>
        public string? KeyId { get; set; }

        /// <summary>App Store Server API: bundle ID of the app that signed data must belong to.</summary>
        public string? BundleId { get; set; }

        /// <summary>App Store Server API: content of the private key file (.p8) downloaded from App Store Connect, in PKCS#8 PEM format.</summary>
        public string? PrivateKey { get; set; }

        /// <summary>App Store Server API: the app's Apple ID in the App Store. Required when <see cref="VerificationType"/> is <see cref="AppleReceiptVerificationType.Production"/>.</summary>
        public long? AppAppleId { get; set; }

        /// <summary>
        /// App Store Server API: DER-encoded root certificates that signed data must chain to. When empty, Apple Root CA - G3 embedded in this library is used.
        /// </summary>
        public IList<byte[]> TrustedRootCertificates { get; set; } = new List<byte[]>();

        /// <summary>
        /// App Store Server API: when true, certificates are checked for revocation online and validated at the current time.
        /// When false, no network access is made and certificates are validated at the time the data was signed.
        /// </summary>
        public bool EnableOnlineChecks { get; set; } = true;

        /// <summary>App Store Server API: lifetime of generated bearer tokens. Must be positive and not longer than 60 minutes.</summary>
        public TimeSpan TokenLifetime { get; set; } = DefaultTokenLifetime;

        /// <summary>
        /// App Store Server API: replaces the API host chosen from <see cref="VerificationType"/>, for example for a test server. The bearer token is sent to this address.
        /// </summary>
        public Uri? ApiBaseAddress { get; set; }

        /// <summary>The API host requests are sent to: <see cref="ApiBaseAddress"/> or the host of <see cref="VerificationType"/>.</summary>
        public Uri GetApiBaseAddress() =>
            ApiBaseAddress ?? (VerificationType == AppleReceiptVerificationType.Sandbox ? SandboxApiBaseAddress : ProductionApiBaseAddress);

        /// <summary>
        /// Returns the problems that prevent verifying signed data with these settings; empty when the settings are usable.
        /// </summary>
        public IReadOnlyList<string> GetSignedDataVerificationErrors()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(BundleId))
            {
                errors.Add($"{nameof(BundleId)} is required.");
            }

            if (!System.Enum.IsDefined(typeof(AppleReceiptVerificationType), VerificationType))
            {
                errors.Add($"{nameof(VerificationType)} must be {nameof(AppleReceiptVerificationType.Production)} or {nameof(AppleReceiptVerificationType.Sandbox)}.");
            }

            if (VerificationType == AppleReceiptVerificationType.Production && AppAppleId is null)
            {
                errors.Add($"{nameof(AppAppleId)} is required when {nameof(VerificationType)} is {nameof(AppleReceiptVerificationType.Production)}.");
            }

            if (TrustedRootCertificates is null)
            {
                errors.Add($"{nameof(TrustedRootCertificates)} must not be null; leave it empty to use Apple Root CA - G3.");
            }
            else
            {
                for (var i = 0; i < TrustedRootCertificates.Count; i++)
                {
                    if (TrustedRootCertificates[i] is null || TrustedRootCertificates[i].Length == 0)
                    {
                        errors.Add($"{nameof(TrustedRootCertificates)}[{i}] is empty.");
                    }
                }
            }

            return errors;
        }

        /// <summary>
        /// Returns the problems that prevent generating App Store Server API bearer tokens with these settings; empty when the settings are usable.
        /// </summary>
        public IReadOnlyList<string> GetBearerTokenErrors()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(IssuerId))
            {
                errors.Add($"{nameof(IssuerId)} is required.");
            }

            if (string.IsNullOrWhiteSpace(KeyId))
            {
                errors.Add($"{nameof(KeyId)} is required.");
            }

            if (string.IsNullOrWhiteSpace(BundleId))
            {
                errors.Add($"{nameof(BundleId)} is required.");
            }

            if (string.IsNullOrWhiteSpace(PrivateKey))
            {
                errors.Add($"{nameof(PrivateKey)} is required.");
            }

            if (TokenLifetime <= TimeSpan.Zero || TokenLifetime > MaxTokenLifetime)
            {
                errors.Add($"{nameof(TokenLifetime)} must be greater than zero and not longer than {MaxTokenLifetime.TotalMinutes} minutes.");
            }

            return errors;
        }

        /// <summary>
        /// Returns the problems that prevent calling the App Store Server API with these settings: the bearer token settings,
        /// the signed data settings used to verify responses, and the API address. Empty when the settings are usable.
        /// </summary>
        public IReadOnlyList<string> GetApiClientErrors()
        {
            var errors = new List<string>(GetBearerTokenErrors());
            foreach (var error in GetSignedDataVerificationErrors())
            {
                if (!errors.Contains(error))
                {
                    errors.Add(error);
                }
            }

            if (ApiBaseAddress is not null
                && (!ApiBaseAddress.IsAbsoluteUri || (ApiBaseAddress.Scheme != Uri.UriSchemeHttps && ApiBaseAddress.Scheme != Uri.UriSchemeHttp)))
            {
                errors.Add($"{nameof(ApiBaseAddress)} must be an absolute http or https address.");
            }

            return errors;
        }

        internal static void ThrowIfInvalid(IReadOnlyList<string> errors)
        {
            if (errors.Count > 0)
            {
                throw new ArgumentException($"Invalid {nameof(AppleReceiptVerificationSettings)}: {string.Join(" ", errors)}", "options");
            }
        }
    }
}
