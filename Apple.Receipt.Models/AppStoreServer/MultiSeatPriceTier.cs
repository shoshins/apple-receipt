#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// A price tier of a multiseat purchase.
    /// </summary>
    public sealed class MultiSeatPriceTier
    {
        /// <summary>Per-seat price, in thousandths of the currency unit. (<c>price</c>)</summary>
        [JsonPropertyName("price")]
        public long? Price { get; set; }

        /// <summary>Seat count covered by this tier. (<c>quantity</c>)</summary>
        [JsonPropertyName("quantity")]
        public int? Quantity { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
