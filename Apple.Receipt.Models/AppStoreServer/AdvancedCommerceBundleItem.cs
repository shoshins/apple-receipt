#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// The individual item of an Advanced Commerce bundle subscription.
    /// </summary>
    public sealed class AdvancedCommerceBundleItem
    {
        /// <summary>SKU you assigned to this item. (<c>SKU</c>)</summary>
        [JsonPropertyName("SKU")]
        public string? Sku { get; set; }

        /// <summary>Descriptive text you supplied for the item. (<c>description</c>)</summary>
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        /// <summary>Name you supplied for showing the item. (<c>displayName</c>)</summary>
        [JsonPropertyName("displayName")]
        public string? DisplayName { get; set; }

        /// <summary>Item price, in thousandths of the currency unit. (<c>price</c>)</summary>
        [JsonPropertyName("price")]
        public long? Price { get; set; }

        /// <summary>The tax code. (<c>taxCode</c>)</summary>
        [JsonPropertyName("taxCode")]
        public string? TaxCode { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
