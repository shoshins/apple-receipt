#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// Seat information of the next renewal of a multiseat purchase.
    /// </summary>
    public sealed class RenewalMultiSeatInfo
    {
        /// <summary>The price tiers of the seats that renew. (<c>renewalPriceTiers</c>)</summary>
        [JsonPropertyName("renewalPriceTiers")]
        public IReadOnlyList<MultiSeatPriceTier>? RenewalPriceTiers { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
