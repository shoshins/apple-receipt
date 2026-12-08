#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// One pricing band for seats in an Advanced Commerce multiseat item.
    /// </summary>
    public sealed class AdvancedCommerceSeatPriceTier
    {
        /// <summary>The highest seat quantity of the tier; absent for the last tier. (<c>maximumSeatQuantity</c>)</summary>
        [JsonPropertyName("maximumSeatQuantity")]
        public int? MaximumSeatQuantity { get; set; }

        /// <summary>Per-seat price, in thousandths of the currency unit. (<c>price</c>)</summary>
        [JsonPropertyName("price")]
        public long? Price { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
