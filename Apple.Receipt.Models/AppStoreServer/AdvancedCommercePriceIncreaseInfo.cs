#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// A pending or scheduled Advanced Commerce price increase.
    /// </summary>
    public sealed class AdvancedCommercePriceIncreaseInfo
    {
        /// <summary>The SKUs whose price changes together with this item. (<c>dependentSKUs</c>)</summary>
        [JsonPropertyName("dependentSKUs")]
        public IReadOnlyList<string>? DependentSkus { get; set; }

        /// <summary>Price after the increase, in thousandths of the currency unit. (<c>price</c>)</summary>
        [JsonPropertyName("price")]
        public long? Price { get; set; }

        /// <summary>The status of the price increase. Raw value as sent (<c>status</c>).</summary>
        [JsonPropertyName("status")]
        public string? RawStatus { get; set; }

        /// <summary>The status of the price increase. Null when absent or not a known value; see <see cref="RawStatus"/>.</summary>
        [JsonIgnore]
        public AdvancedCommercePriceIncreaseStatus? Status => RawValues.ToEnum<AdvancedCommercePriceIncreaseStatus>(RawStatus);

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
