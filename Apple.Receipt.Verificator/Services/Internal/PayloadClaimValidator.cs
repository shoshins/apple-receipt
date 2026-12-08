#nullable enable

using System;
using System.Text.Json;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Models.AppStoreServer;

namespace Apple.Receipt.Verificator.Services.Internal
{
    /// <summary>
    /// Which identifying values of a verified payload to compare with the configured ones.
    /// </summary>
    [Flags]
    internal enum PayloadClaims
    {
        /// <summary>No checks.</summary>
        None = 0,

        /// <summary>The <c>bundleId</c> property must equal the configured bundle ID.</summary>
        BundleId = 1,

        /// <summary>In the production environment, the <c>appAppleId</c> property must equal the configured app Apple ID.</summary>
        AppAppleId = 2,

        /// <summary>The environment property must equal the configured environment.</summary>
        Environment = 4
    }

    /// <summary>
    /// Compares the bundle ID, app Apple ID and environment found in verified signed data with the configured values,
    /// in the same order as Apple's App Store Server Library: app identifiers first, then the environment.
    /// </summary>
    internal sealed class PayloadClaimValidator
    {
        /// <summary>Name of the property holding the environment in transactions, renewal info and notification data.</summary>
        public const string EnvironmentProperty = "environment";

        /// <summary>Name of the property holding the environment in an app transaction.</summary>
        public const string ReceiptTypeProperty = "receiptType";

        private const string BundleIdProperty = "bundleId";
        private const string AppAppleIdProperty = "appAppleId";

        /// <summary>Creates a validator. <paramref name="appAppleId"/> is required for the production environment.</summary>
        public PayloadClaimValidator(string bundleId, AppleReceiptVerificationType environment, long? appAppleId)
        {
            if (string.IsNullOrWhiteSpace(bundleId))
            {
                throw new ArgumentException("A bundle ID is required.", nameof(bundleId));
            }

            if (!Enum.IsDefined(typeof(AppleReceiptVerificationType), environment))
            {
                throw new ArgumentOutOfRangeException(nameof(environment));
            }

            if (environment == AppleReceiptVerificationType.Production && appAppleId is null)
            {
                throw new ArgumentException("An app Apple ID is required when the environment is Production.", nameof(appAppleId));
            }

            BundleId = bundleId;
            Environment = environment;
            AppAppleId = appAppleId;
        }

        /// <summary>The expected bundle ID.</summary>
        public string BundleId { get; }

        /// <summary>The expected environment.</summary>
        public AppleReceiptVerificationType Environment { get; }

        /// <summary>The expected app Apple ID; only compared in the production environment.</summary>
        public long? AppAppleId { get; }

        /// <summary>Throws <see cref="VerificationFailure.InvalidAppIdentifier"/> unless <paramref name="bundleId"/> equals the configured bundle ID.</summary>
        public void ValidateBundleId(string? bundleId)
        {
            if (!string.Equals(bundleId, BundleId, StringComparison.Ordinal))
            {
                throw new VerificationException(VerificationFailure.InvalidAppIdentifier, "The bundle ID does not match.");
            }
        }

        /// <summary>In the production environment, throws <see cref="VerificationFailure.InvalidAppIdentifier"/> unless <paramref name="appAppleId"/> equals the configured value.</summary>
        public void ValidateAppAppleId(long? appAppleId)
        {
            if (Environment == AppleReceiptVerificationType.Production && appAppleId != AppAppleId)
            {
                throw new VerificationException(VerificationFailure.InvalidAppIdentifier, "The app Apple ID does not match.");
            }
        }

        /// <summary>Throws <see cref="VerificationFailure.InvalidEnvironment"/> unless <paramref name="environment"/> is the configured environment's JSON value.</summary>
        public void ValidateEnvironment(string? environment)
        {
            if (!string.Equals(environment, ToJsonValue(Environment), StringComparison.Ordinal))
            {
                throw new VerificationException(VerificationFailure.InvalidEnvironment, "The environment does not match.");
            }
        }

        /// <summary>
        /// Reads <c>bundleId</c>, <c>appAppleId</c> and the environment property from a JSON object and validates the requested ones.
        /// A missing object or property, or a value of the wrong JSON type, counts as a mismatch.
        /// </summary>
        /// <param name="payloadObject">The object holding the values, for example the payload itself or its <c>data</c> property.</param>
        /// <param name="claims">The values to validate.</param>
        /// <param name="environmentProperty">The property holding the environment: <see cref="EnvironmentProperty"/> or <see cref="ReceiptTypeProperty"/>.</param>
        public void Validate(JsonElement payloadObject, PayloadClaims claims, string environmentProperty = EnvironmentProperty)
        {
            if ((claims & PayloadClaims.BundleId) != 0)
            {
                ValidateBundleId(GetString(payloadObject, BundleIdProperty));
            }

            if ((claims & PayloadClaims.AppAppleId) != 0)
            {
                ValidateAppAppleId(GetInt64(payloadObject, AppAppleIdProperty));
            }

            if ((claims & PayloadClaims.Environment) != 0)
            {
                ValidateEnvironment(GetString(payloadObject, environmentProperty));
            }
        }

        internal static string ToJsonValue(AppleReceiptVerificationType environment) =>
            environment == AppleReceiptVerificationType.Production ? "Production" : "Sandbox";

        private static string? GetString(JsonElement element, string property) =>
            element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(property, out var value)
            && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;

        private static long? GetInt64(JsonElement element, string property) =>
            element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(property, out var value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetInt64(out var number)
                ? number
                : null;
    }
}
