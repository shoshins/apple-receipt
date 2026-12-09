#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// Progress and price of a 12-month commitment billed monthly.
    /// </summary>
    public sealed class TransactionCommitmentInfo
    {
        /// <summary>The current billing period, from 1 to 12. (<c>billingPeriodNumber</c>)</summary>
        [JsonPropertyName("billingPeriodNumber")]
        public int? BillingPeriodNumber { get; set; }

        /// <summary>When the commitment expires. Raw value: UNIX time in milliseconds (<c>commitmentExpiresDate</c>).</summary>
        [JsonPropertyName("commitmentExpiresDate")]
        public long? RawCommitmentExpiresDate { get; set; }

        /// <summary>When the commitment expires. Null when absent or out of range; see <see cref="RawCommitmentExpiresDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? CommitmentExpiresDate => RawValues.ToDate(RawCommitmentExpiresDate);

        /// <summary>Price of the commitment, in thousandths of the currency unit. (<c>commitmentPrice</c>)</summary>
        [JsonPropertyName("commitmentPrice")]
        public long? CommitmentPrice { get; set; }

        /// <summary>The number of billing periods in the commitment. (<c>totalBillingPeriods</c>)</summary>
        [JsonPropertyName("totalBillingPeriods")]
        public int? TotalBillingPeriods { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
