#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Services.Internal;

namespace Apple.Receipt.Verificator.Models.AppStoreServer.Internal
{
    /// <summary>
    /// Latest signed transaction and renewal info for one auto-renewable subscription.
    /// </summary>
    internal sealed class LastTransactionsItem
    {
        /// <summary>Original transaction ID that identifies the subscription. (<c>originalTransactionId</c>)</summary>
        [JsonPropertyName("originalTransactionId")]
        public string? OriginalTransactionId { get; set; }

        /// <summary>Current state of the subscription, such as active or expired. Raw value as sent (<c>status</c>).</summary>
        [JsonPropertyName("status")]
        public int? RawStatus { get; set; }

        /// <summary>Current state of the subscription, such as active or expired. Null when absent or not a known value; see <see cref="RawStatus"/>.</summary>
        [JsonIgnore]
        public SubscriptionStatus? Status => RawValues.ToEnum<SubscriptionStatus>(RawStatus);

        /// <summary>Signed renewal information (JWS); not verified. (<c>signedRenewalInfo</c>)</summary>
        [JsonPropertyName("signedRenewalInfo")]
        public string? SignedRenewalInfo { get; set; }

        /// <summary>Signed transaction information (JWS); not verified. (<c>signedTransactionInfo</c>)</summary>
        [JsonPropertyName("signedTransactionInfo")]
        public string? SignedTransactionInfo { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
