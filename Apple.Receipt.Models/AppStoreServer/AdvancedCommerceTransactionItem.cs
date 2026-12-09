#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// An item of an Advanced Commerce transaction.
    /// </summary>
    public sealed class AdvancedCommerceTransactionItem
    {
        /// <summary>SKU you assigned to this item. (<c>SKU</c>)</summary>
        [JsonPropertyName("SKU")]
        public string? Sku { get; set; }

        /// <summary>The individual item of a bundle subscription. (<c>bundleItem</c>)</summary>
        [JsonPropertyName("bundleItem")]
        public AdvancedCommerceBundleItem? BundleItem { get; set; }

        /// <summary>Descriptive text you supplied for the item. (<c>description</c>)</summary>
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        /// <summary>Name you supplied for showing the item. (<c>displayName</c>)</summary>
        [JsonPropertyName("displayName")]
        public string? DisplayName { get; set; }

        /// <summary>The offer applied to the item. (<c>offer</c>)</summary>
        [JsonPropertyName("offer")]
        public AdvancedCommerceOffer? Offer { get; set; }

        /// <summary>The partners or creators of the item. (<c>partners</c>)</summary>
        [JsonPropertyName("partners")]
        public IReadOnlyList<AdvancedCommercePartner>? Partners { get; set; }

        /// <summary>Item price, in thousandths of the currency unit. (<c>price</c>)</summary>
        [JsonPropertyName("price")]
        public long? Price { get; set; }

        /// <summary>The refunds of the item. (<c>refunds</c>)</summary>
        [JsonPropertyName("refunds")]
        public IReadOnlyList<AdvancedCommerceRefund>? Refunds { get; set; }

        /// <summary>When the item was revoked. Raw value: UNIX time in milliseconds (<c>revocationDate</c>).</summary>
        [JsonPropertyName("revocationDate")]
        public long? RawRevocationDate { get; set; }

        /// <summary>When the item was revoked. Null when absent or out of range; see <see cref="RawRevocationDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? RevocationDate => RawValues.ToDate(RawRevocationDate);

        /// <summary>The seat price tiers of a multiseat item. (<c>seatPriceTiers</c>)</summary>
        [JsonPropertyName("seatPriceTiers")]
        public IReadOnlyList<AdvancedCommerceSeatPriceTier>? SeatPriceTiers { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
