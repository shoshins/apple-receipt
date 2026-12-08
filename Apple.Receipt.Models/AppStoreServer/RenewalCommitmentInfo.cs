#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// How a 12-month commitment billed monthly will renew.
    /// </summary>
    public sealed class RenewalCommitmentInfo
    {
        /// <summary>The product that the commitment renews to. (<c>commitmentAutoRenewProductId</c>)</summary>
        [JsonPropertyName("commitmentAutoRenewProductId")]
        public string? CommitmentAutoRenewProductId { get; set; }

        /// <summary>Whether the commitment renews. Raw value as sent (<c>commitmentAutoRenewStatus</c>).</summary>
        [JsonPropertyName("commitmentAutoRenewStatus")]
        public int? RawCommitmentAutoRenewStatus { get; set; }

        /// <summary>Whether the commitment renews. Null when absent or not a known value; see <see cref="RawCommitmentAutoRenewStatus"/>.</summary>
        [JsonIgnore]
        public AutoRenewStatus? CommitmentAutoRenewStatus => RawValues.ToEnum<AutoRenewStatus>(RawCommitmentAutoRenewStatus);

        /// <summary>The billing plan of the commitment renewal. Raw value as sent (<c>commitmentRenewalBillingPlanType</c>).</summary>
        [JsonPropertyName("commitmentRenewalBillingPlanType")]
        public string? RawCommitmentRenewalBillingPlanType { get; set; }

        /// <summary>The billing plan of the commitment renewal. Null when absent or not a known value; see <see cref="RawCommitmentRenewalBillingPlanType"/>.</summary>
        [JsonIgnore]
        public BillingPlanType? CommitmentRenewalBillingPlanType => RawValues.ToEnum<BillingPlanType>(RawCommitmentRenewalBillingPlanType);

        /// <summary>When the commitment renews. Raw value: UNIX time in milliseconds (<c>commitmentRenewalDate</c>).</summary>
        [JsonPropertyName("commitmentRenewalDate")]
        public long? RawCommitmentRenewalDate { get; set; }

        /// <summary>When the commitment renews. Null when absent or out of range; see <see cref="RawCommitmentRenewalDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? CommitmentRenewalDate => RawValues.ToDate(RawCommitmentRenewalDate);

        /// <summary>Price of the renewed commitment, in thousandths of the currency unit. (<c>commitmentRenewalPrice</c>)</summary>
        [JsonPropertyName("commitmentRenewalPrice")]
        public long? CommitmentRenewalPrice { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
