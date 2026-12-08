#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// The <c>data</c> object of a notification. The nested signed strings are not verified; use <c>IAppStoreVerificatorService</c> (Apple.Receipt.Verificator) to verify and decode them.
    /// </summary>
    public sealed class NotificationData
    {
        /// <summary>The app's Apple ID, the number the App Store assigns to it; absent in the sandbox. (<c>appAppleId</c>)</summary>
        [JsonPropertyName("appAppleId")]
        public long? AppAppleId { get; set; }

        /// <summary>Bundle ID of the app the data belongs to. (<c>bundleId</c>)</summary>
        [JsonPropertyName("bundleId")]
        public string? BundleId { get; set; }

        /// <summary>The build version of the app. (<c>bundleVersion</c>)</summary>
        [JsonPropertyName("bundleVersion")]
        public string? BundleVersion { get; set; }

        /// <summary>Why the customer requested a refund; present for <c>CONSUMPTION_REQUEST</c>. Raw value as sent (<c>consumptionRequestReason</c>).</summary>
        [JsonPropertyName("consumptionRequestReason")]
        public string? RawConsumptionRequestReason { get; set; }

        /// <summary>Why the customer requested a refund; present for <c>CONSUMPTION_REQUEST</c>. Null when absent or not a known value; see <see cref="RawConsumptionRequestReason"/>.</summary>
        [JsonIgnore]
        public ConsumptionRequestReason? ConsumptionRequestReason => RawValues.ToEnum<ConsumptionRequestReason>(RawConsumptionRequestReason);

        /// <summary>The server environment. Raw value as sent (<c>environment</c>).</summary>
        [JsonPropertyName("environment")]
        public string? RawEnvironment { get; set; }

        /// <summary>The server environment. Null when absent or not a known value; see <see cref="RawEnvironment"/>.</summary>
        [JsonIgnore]
        public AppStoreEnvironment? Environment => RawValues.ToEnum<AppStoreEnvironment>(RawEnvironment);

        /// <summary>Signed subscription renewal information (JWS); not verified. (<c>signedRenewalInfo</c>)</summary>
        [JsonPropertyName("signedRenewalInfo")]
        public string? SignedRenewalInfo { get; set; }

        /// <summary>Signed transaction information (JWS); not verified. (<c>signedTransactionInfo</c>)</summary>
        [JsonPropertyName("signedTransactionInfo")]
        public string? SignedTransactionInfo { get; set; }

        /// <summary>Subscription state, such as active or expired, as of <c>signedDate</c>. Raw value as sent (<c>status</c>).</summary>
        [JsonPropertyName("status")]
        public int? RawStatus { get; set; }

        /// <summary>Subscription state, such as active or expired, as of <c>signedDate</c>. Null when absent or not a known value; see <see cref="RawStatus"/>.</summary>
        [JsonIgnore]
        public SubscriptionStatus? Status => RawValues.ToEnum<SubscriptionStatus>(RawStatus);

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
