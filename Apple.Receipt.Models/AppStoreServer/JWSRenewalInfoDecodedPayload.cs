#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// Signed details of how an auto-renewable subscription will renew (decoded <c>JWSRenewalInfo</c>).
    /// </summary>
    public sealed class JWSRenewalInfoDecodedPayload
    {
        /// <summary>UUID your app set to link the next renewal to an account in your system. Raw value as sent (<c>appAccountToken</c>).</summary>
        [JsonPropertyName("appAccountToken")]
        public string? RawAppAccountToken { get; set; }

        /// <summary>UUID your app set to link the next renewal to an account in your system. Null when absent or not a UUID; see <see cref="RawAppAccountToken"/>.</summary>
        [JsonIgnore]
        public Guid? AppAccountToken => RawValues.ToGuid(RawAppAccountToken);

        /// <summary>Apple's ID for the app transaction, the customer's acquisition of the app. (<c>appTransactionId</c>)</summary>
        [JsonPropertyName("appTransactionId")]
        public string? AppTransactionId { get; set; }

        /// <summary>Product ID that will be billed at the next renewal. (<c>autoRenewProductId</c>)</summary>
        [JsonPropertyName("autoRenewProductId")]
        public string? AutoRenewProductId { get; set; }

        /// <summary>The renewal status. Raw value as sent (<c>autoRenewStatus</c>).</summary>
        [JsonPropertyName("autoRenewStatus")]
        public int? RawAutoRenewStatus { get; set; }

        /// <summary>The renewal status. Null when absent or not a known value; see <see cref="RawAutoRenewStatus"/>.</summary>
        [JsonIgnore]
        public AutoRenewStatus? AutoRenewStatus => RawValues.ToEnum<AutoRenewStatus>(RawAutoRenewStatus);

        /// <summary>The ISO 4217 currency code of <c>renewalPrice</c>. (<c>currency</c>)</summary>
        [JsonPropertyName("currency")]
        public string? Currency { get; set; }

        /// <summary>How a 12-month commitment billed monthly will renew. (<c>commitmentInfo</c>)</summary>
        [JsonPropertyName("commitmentInfo")]
        public RenewalCommitmentInfo? CommitmentInfo { get; set; }

        /// <summary>Win-back offers this customer can redeem, by offer ID. (<c>eligibleWinBackOfferIds</c>)</summary>
        [JsonPropertyName("eligibleWinBackOfferIds")]
        public IReadOnlyList<string>? EligibleWinBackOfferIds { get; set; }

        /// <summary>The server environment. Raw value as sent (<c>environment</c>).</summary>
        [JsonPropertyName("environment")]
        public string? RawEnvironment { get; set; }

        /// <summary>The server environment. Null when absent or not a known value; see <see cref="RawEnvironment"/>.</summary>
        [JsonIgnore]
        public AppStoreEnvironment? Environment => RawValues.ToEnum<AppStoreEnvironment>(RawEnvironment);

        /// <summary>What caused the subscription to lapse. Raw value as sent (<c>expirationIntent</c>).</summary>
        [JsonPropertyName("expirationIntent")]
        public int? RawExpirationIntent { get; set; }

        /// <summary>What caused the subscription to lapse. Null when absent or not a known value; see <see cref="RawExpirationIntent"/>.</summary>
        [JsonIgnore]
        public ExpirationIntent? ExpirationIntent => RawValues.ToEnum<ExpirationIntent>(RawExpirationIntent);

        /// <summary>When the billing grace period ends. Raw value: UNIX time in milliseconds (<c>gracePeriodExpiresDate</c>).</summary>
        [JsonPropertyName("gracePeriodExpiresDate")]
        public long? RawGracePeriodExpiresDate { get; set; }

        /// <summary>When the billing grace period ends. Null when absent or out of range; see <see cref="RawGracePeriodExpiresDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? GracePeriodExpiresDate => RawValues.ToDate(RawGracePeriodExpiresDate);

        /// <summary>Whether the App Store is trying to renew the expired subscription. (<c>isInBillingRetryPeriod</c>)</summary>
        [JsonPropertyName("isInBillingRetryPeriod")]
        public bool? IsInBillingRetryPeriod { get; set; }

        /// <summary>Seat information of the next renewal of a multiseat purchase. (<c>multiSeatInfo</c>)</summary>
        [JsonPropertyName("multiSeatInfo")]
        public RenewalMultiSeatInfo? MultiSeatInfo { get; set; }

        /// <summary>How the customer pays for the offer, for example free trial or pay up front. Raw value as sent (<c>offerDiscountType</c>).</summary>
        [JsonPropertyName("offerDiscountType")]
        public string? RawOfferDiscountType { get; set; }

        /// <summary>How the customer pays for the offer, for example free trial or pay up front. Null when absent or not a known value; see <see cref="RawOfferDiscountType"/>.</summary>
        [JsonIgnore]
        public OfferDiscountType? OfferDiscountType => RawValues.ToEnum<OfferDiscountType>(RawOfferDiscountType);

        /// <summary>Offer code redeemed, or ID of the promotional offer applied. (<c>offerIdentifier</c>)</summary>
        [JsonPropertyName("offerIdentifier")]
        public string? OfferIdentifier { get; set; }

        /// <summary>Length of the offer as an ISO 8601 duration string. (<c>offerPeriod</c>)</summary>
        [JsonPropertyName("offerPeriod")]
        public string? OfferPeriod { get; set; }

        /// <summary>Kind of offer applied, such as introductory or promotional. Raw value as sent (<c>offerType</c>).</summary>
        [JsonPropertyName("offerType")]
        public int? RawOfferType { get; set; }

        /// <summary>Kind of offer applied, such as introductory or promotional. Null when absent or not a known value; see <see cref="RawOfferType"/>.</summary>
        [JsonIgnore]
        public OfferType? OfferType => RawValues.ToEnum<OfferType>(RawOfferType);

        /// <summary>ID of the first transaction of this purchase. (<c>originalTransactionId</c>)</summary>
        [JsonPropertyName("originalTransactionId")]
        public string? OriginalTransactionId { get; set; }

        /// <summary>Where the customer stands on an upcoming price increase. Raw value as sent (<c>priceIncreaseStatus</c>).</summary>
        [JsonPropertyName("priceIncreaseStatus")]
        public int? RawPriceIncreaseStatus { get; set; }

        /// <summary>Where the customer stands on an upcoming price increase. Null when absent or not a known value; see <see cref="RawPriceIncreaseStatus"/>.</summary>
        [JsonIgnore]
        public PriceIncreaseStatus? PriceIncreaseStatus => RawValues.ToEnum<PriceIncreaseStatus>(RawPriceIncreaseStatus);

        /// <summary>ID of the product, as defined in App Store Connect. (<c>productId</c>)</summary>
        [JsonPropertyName("productId")]
        public string? ProductId { get; set; }

        /// <summary>Start of the current run of the subscription; gaps of 60 days or less do not break the run. Raw value: UNIX time in milliseconds (<c>recentSubscriptionStartDate</c>).</summary>
        [JsonPropertyName("recentSubscriptionStartDate")]
        public long? RawRecentSubscriptionStartDate { get; set; }

        /// <summary>Start of the current run of the subscription; gaps of 60 days or less do not break the run. Null when absent or out of range; see <see cref="RawRecentSubscriptionStartDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? RecentSubscriptionStartDate => RawValues.ToDate(RawRecentSubscriptionStartDate);

        /// <summary>The billing plan of the next renewal. Raw value as sent (<c>renewalBillingPlanType</c>).</summary>
        [JsonPropertyName("renewalBillingPlanType")]
        public string? RawRenewalBillingPlanType { get; set; }

        /// <summary>The billing plan of the next renewal. Null when absent or not a known value; see <see cref="RawRenewalBillingPlanType"/>.</summary>
        [JsonIgnore]
        public BillingPlanType? RenewalBillingPlanType => RawValues.ToEnum<BillingPlanType>(RawRenewalBillingPlanType);

        /// <summary>When the most recent subscription purchase expires. Raw value: UNIX time in milliseconds (<c>renewalDate</c>).</summary>
        [JsonPropertyName("renewalDate")]
        public long? RawRenewalDate { get; set; }

        /// <summary>When the most recent subscription purchase expires. Null when absent or out of range; see <see cref="RawRenewalDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? RenewalDate => RawValues.ToDate(RawRenewalDate);

        /// <summary>Price of the next renewal, in thousandths of the currency unit. (<c>renewalPrice</c>)</summary>
        [JsonPropertyName("renewalPrice")]
        public long? RenewalPrice { get; set; }

        /// <summary>Seat count for the next renewal. (<c>renewalQuantity</c>)</summary>
        [JsonPropertyName("renewalQuantity")]
        public int? RenewalQuantity { get; set; }

        /// <summary>When the App Store signed the data. Raw value: UNIX time in milliseconds (<c>signedDate</c>).</summary>
        [JsonPropertyName("signedDate")]
        public long? RawSignedDate { get; set; }

        /// <summary>When the App Store signed the data. Null when absent or out of range; see <see cref="RawSignedDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? SignedDate => RawValues.ToDate(RawSignedDate);

        /// <summary>Extra details carried only by Advanced Commerce SKUs. (<c>advancedCommerceInfo</c>)</summary>
        [JsonPropertyName("advancedCommerceInfo")]
        public AdvancedCommerceRenewalInfo? AdvancedCommerceInfo { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
