#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// A refund of an Advanced Commerce item.
    /// </summary>
    public sealed class AdvancedCommerceRefund
    {
        /// <summary>Amount given back, in thousandths of the currency unit. (<c>refundAmount</c>)</summary>
        [JsonPropertyName("refundAmount")]
        public long? RefundAmount { get; set; }

        /// <summary>When the refund was made. Raw value: UNIX time in milliseconds (<c>refundDate</c>).</summary>
        [JsonPropertyName("refundDate")]
        public long? RawRefundDate { get; set; }

        /// <summary>When the refund was made. Null when absent or out of range; see <see cref="RawRefundDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? RefundDate => RawValues.ToDate(RawRefundDate);

        /// <summary>Why the refund was issued. Raw value as sent (<c>refundReason</c>).</summary>
        [JsonPropertyName("refundReason")]
        public string? RawRefundReason { get; set; }

        /// <summary>Why the refund was issued. Null when absent or not a known value; see <see cref="RawRefundReason"/>.</summary>
        [JsonIgnore]
        public AdvancedCommerceRefundReason? RefundReason => RawValues.ToEnum<AdvancedCommerceRefundReason>(RawRefundReason);

        /// <summary>Whether the refund was full, prorated or a custom amount. Raw value as sent (<c>refundType</c>).</summary>
        [JsonPropertyName("refundType")]
        public string? RawRefundType { get; set; }

        /// <summary>Whether the refund was full, prorated or a custom amount. Null when absent or not a known value; see <see cref="RawRefundType"/>.</summary>
        [JsonIgnore]
        public AdvancedCommerceRefundType? RefundType => RawValues.ToEnum<AdvancedCommerceRefundType>(RawRefundType);

        /// <summary>How many seats the refund took away. (<c>revokedSeatQuantity</c>)</summary>
        [JsonPropertyName("revokedSeatQuantity")]
        public int? RevokedSeatQuantity { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
