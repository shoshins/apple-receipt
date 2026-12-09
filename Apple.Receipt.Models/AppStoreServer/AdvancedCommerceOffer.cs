#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// An Advanced Commerce offer.
    /// </summary>
    public sealed class AdvancedCommerceOffer
    {
        /// <summary>The duration of an offer period. Raw value as sent (<c>period</c>).</summary>
        [JsonPropertyName("period")]
        public string? RawPeriod { get; set; }

        /// <summary>The duration of an offer period. Null when absent or not a known value; see <see cref="RawPeriod"/>.</summary>
        [JsonIgnore]
        public AdvancedCommerceOfferPeriod? Period => RawValues.ToEnum<AdvancedCommerceOfferPeriod>(RawPeriod);

        /// <summary>The number of offer periods. (<c>periodCount</c>)</summary>
        [JsonPropertyName("periodCount")]
        public int? PeriodCount { get; set; }

        /// <summary>Price during the offer, in thousandths of the currency unit. (<c>price</c>)</summary>
        [JsonPropertyName("price")]
        public long? Price { get; set; }

        /// <summary>The reason for the offer. Raw value as sent (<c>reason</c>).</summary>
        [JsonPropertyName("reason")]
        public string? RawReason { get; set; }

        /// <summary>The reason for the offer. Null when absent or not a known value; see <see cref="RawReason"/>.</summary>
        [JsonIgnore]
        public AdvancedCommerceOfferReason? Reason => RawValues.ToEnum<AdvancedCommerceOfferReason>(RawReason);

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
