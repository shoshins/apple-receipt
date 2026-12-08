#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// Purchase details of an Advanced Commerce SKU.
    /// </summary>
    public sealed class AdvancedCommerceTransactionInfo
    {
        /// <summary>Display texts (name and description) of the purchase. (<c>descriptors</c>)</summary>
        [JsonPropertyName("descriptors")]
        public AdvancedCommerceDescriptors? Descriptors { get; set; }

        /// <summary>Expected tax, in thousandths of the currency unit. (<c>estimatedTax</c>)</summary>
        [JsonPropertyName("estimatedTax")]
        public long? EstimatedTax { get; set; }

        /// <summary>The items in the transaction. (<c>items</c>)</summary>
        [JsonPropertyName("items")]
        public IReadOnlyList<AdvancedCommerceTransactionItem>? Items { get; set; }

        /// <summary>The duration of the subscription period. Raw value as sent (<c>period</c>).</summary>
        [JsonPropertyName("period")]
        public string? RawPeriod { get; set; }

        /// <summary>The duration of the subscription period. Null when absent or not a known value; see <see cref="RawPeriod"/>.</summary>
        [JsonIgnore]
        public AdvancedCommercePeriod? Period => RawValues.ToEnum<AdvancedCommercePeriod>(RawPeriod);

        /// <summary>The request reference identifier. (<c>requestReferenceId</c>)</summary>
        [JsonPropertyName("requestReferenceId")]
        public string? RequestReferenceId { get; set; }

        /// <summary>The tax code. (<c>taxCode</c>)</summary>
        [JsonPropertyName("taxCode")]
        public string? TaxCode { get; set; }

        /// <summary>Price before tax, in thousandths of the currency unit. (<c>taxExclusivePrice</c>)</summary>
        [JsonPropertyName("taxExclusivePrice")]
        public long? TaxExclusivePrice { get; set; }

        /// <summary>The tax rate as a decimal string. (<c>taxRate</c>)</summary>
        [JsonPropertyName("taxRate")]
        public string? TaxRate { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
