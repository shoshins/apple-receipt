#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// Signed record of one in-app purchase transaction (decoded <c>JWSTransaction</c>).
    /// </summary>
    public sealed class JWSTransactionDecodedPayload
    {
        /// <summary>Why the subscription period has more than one transaction. Raw value as sent (<c>additionalTransactionReason</c>).</summary>
        [JsonPropertyName("additionalTransactionReason")]
        public string? RawAdditionalTransactionReason { get; set; }

        /// <summary>Why the subscription period has more than one transaction. Null when absent or not a known value; see <see cref="RawAdditionalTransactionReason"/>.</summary>
        [JsonIgnore]
        public AdditionalTransactionReason? AdditionalTransactionReason => RawValues.ToEnum<AdditionalTransactionReason>(RawAdditionalTransactionReason);

        /// <summary>The UUID the app associated with the purchase. Raw value as sent (<c>appAccountToken</c>).</summary>
        [JsonPropertyName("appAccountToken")]
        public string? RawAppAccountToken { get; set; }

        /// <summary>The UUID the app associated with the purchase. Null when absent or not a UUID; see <see cref="RawAppAccountToken"/>.</summary>
        [JsonIgnore]
        public Guid? AppAccountToken => RawValues.ToGuid(RawAppAccountToken);

        /// <summary>Apple's ID for the app transaction, the customer's acquisition of the app. (<c>appTransactionId</c>)</summary>
        [JsonPropertyName("appTransactionId")]
        public string? AppTransactionId { get; set; }

        /// <summary>Bundle ID of the app the data belongs to. (<c>bundleId</c>)</summary>
        [JsonPropertyName("bundleId")]
        public string? BundleId { get; set; }

        /// <summary>Whether the subscription is paid up front or month by month under a 12-month commitment. Raw value as sent (<c>billingPlanType</c>).</summary>
        [JsonPropertyName("billingPlanType")]
        public string? RawBillingPlanType { get; set; }

        /// <summary>Whether the subscription is paid up front or month by month under a 12-month commitment. Null when absent or not a known value; see <see cref="RawBillingPlanType"/>.</summary>
        [JsonIgnore]
        public BillingPlanType? BillingPlanType => RawValues.ToEnum<BillingPlanType>(RawBillingPlanType);

        /// <summary>The ISO 4217 currency code of <c>price</c>. (<c>currency</c>)</summary>
        [JsonPropertyName("currency")]
        public string? Currency { get; set; }

        /// <summary>Progress and price of a 12-month commitment billed monthly. (<c>commitmentInfo</c>)</summary>
        [JsonPropertyName("commitmentInfo")]
        public TransactionCommitmentInfo? CommitmentInfo { get; set; }

        /// <summary>The server environment. Raw value as sent (<c>environment</c>).</summary>
        [JsonPropertyName("environment")]
        public string? RawEnvironment { get; set; }

        /// <summary>The server environment. Null when absent or not a known value; see <see cref="RawEnvironment"/>.</summary>
        [JsonIgnore]
        public AppStoreEnvironment? Environment => RawValues.ToEnum<AppStoreEnvironment>(RawEnvironment);

        /// <summary>When the subscription expires or renews. Raw value: UNIX time in milliseconds (<c>expiresDate</c>).</summary>
        [JsonPropertyName("expiresDate")]
        public long? RawExpiresDate { get; set; }

        /// <summary>When the subscription expires or renews. Null when absent or out of range; see <see cref="RawExpiresDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? ExpiresDate => RawValues.ToDate(RawExpiresDate);

        /// <summary>How the customer has access to the purchase. Raw value as sent (<c>inAppOwnershipType</c>).</summary>
        [JsonPropertyName("inAppOwnershipType")]
        public string? RawInAppOwnershipType { get; set; }

        /// <summary>How the customer has access to the purchase. Null when absent or not a known value; see <see cref="RawInAppOwnershipType"/>.</summary>
        [JsonIgnore]
        public OwnershipType? InAppOwnershipType => RawValues.ToEnum<OwnershipType>(RawInAppOwnershipType);

        /// <summary>True when this subscription was replaced by an upgrade to a different one. (<c>isUpgraded</c>)</summary>
        [JsonPropertyName("isUpgraded")]
        public bool? IsUpgraded { get; set; }

        /// <summary>Seat information of a multiseat purchase. (<c>multiSeatInfo</c>)</summary>
        [JsonPropertyName("multiSeatInfo")]
        public TransactionMultiSeatInfo? MultiSeatInfo { get; set; }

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

        /// <summary>Time of the first purchase in this series (the original transaction). Raw value: UNIX time in milliseconds (<c>originalPurchaseDate</c>).</summary>
        [JsonPropertyName("originalPurchaseDate")]
        public long? RawOriginalPurchaseDate { get; set; }

        /// <summary>Time of the first purchase in this series (the original transaction). Null when absent or out of range; see <see cref="RawOriginalPurchaseDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? OriginalPurchaseDate => RawValues.ToDate(RawOriginalPurchaseDate);

        /// <summary>ID of the first transaction of this purchase. (<c>originalTransactionId</c>)</summary>
        [JsonPropertyName("originalTransactionId")]
        public string? OriginalTransactionId { get; set; }

        /// <summary>Pre-migration value of the subscription's original transaction ID. (<c>previousOriginalTransactionId</c>)</summary>
        [JsonPropertyName("previousOriginalTransactionId")]
        public string? PreviousOriginalTransactionId { get; set; }

        /// <summary>Recorded purchase price in thousandths of the currency unit, that is, the price times 1000. (<c>price</c>)</summary>
        [JsonPropertyName("price")]
        public long? Price { get; set; }

        /// <summary>ID of the product, as defined in App Store Connect. (<c>productId</c>)</summary>
        [JsonPropertyName("productId")]
        public string? ProductId { get; set; }

        /// <summary>Time the App Store billed the customer for this purchase, restore or renewal. Raw value: UNIX time in milliseconds (<c>purchaseDate</c>).</summary>
        [JsonPropertyName("purchaseDate")]
        public long? RawPurchaseDate { get; set; }

        /// <summary>Time the App Store billed the customer for this purchase, restore or renewal. Null when absent or out of range; see <see cref="RawPurchaseDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? PurchaseDate => RawValues.ToDate(RawPurchaseDate);

        /// <summary>How many items, or seats for a multiseat purchase, were bought. (<c>quantity</c>)</summary>
        [JsonPropertyName("quantity")]
        public int? Quantity { get; set; }

        /// <summary>When the App Store refunded or revoked the transaction. Raw value: UNIX time in milliseconds (<c>revocationDate</c>).</summary>
        [JsonPropertyName("revocationDate")]
        public long? RawRevocationDate { get; set; }

        /// <summary>When the App Store refunded or revoked the transaction. Null when absent or out of range; see <see cref="RawRevocationDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? RevocationDate => RawValues.ToDate(RawRevocationDate);

        /// <summary>The refunded or revoked percentage, in milliunits (0 to 100000). (<c>revocationPercentage</c>)</summary>
        [JsonPropertyName("revocationPercentage")]
        public int? RevocationPercentage { get; set; }

        /// <summary>Why the App Store refunded or revoked the transaction. Raw value as sent (<c>revocationReason</c>).</summary>
        [JsonPropertyName("revocationReason")]
        public int? RawRevocationReason { get; set; }

        /// <summary>Why the App Store refunded or revoked the transaction. Null when absent or not a known value; see <see cref="RawRevocationReason"/>.</summary>
        [JsonIgnore]
        public RevocationReason? RevocationReason => RawValues.ToEnum<RevocationReason>(RawRevocationReason);

        /// <summary>Kind of refund or revocation, for example a full or prorated refund. Raw value as sent (<c>revocationType</c>).</summary>
        [JsonPropertyName("revocationType")]
        public string? RawRevocationType { get; set; }

        /// <summary>Kind of refund or revocation, for example a full or prorated refund. Null when absent or not a known value; see <see cref="RawRevocationType"/>.</summary>
        [JsonIgnore]
        public RevocationType? RevocationType => RawValues.ToEnum<RevocationType>(RawRevocationType);

        /// <summary>When the App Store signed the data. Raw value: UNIX time in milliseconds (<c>signedDate</c>).</summary>
        [JsonPropertyName("signedDate")]
        public long? RawSignedDate { get; set; }

        /// <summary>When the App Store signed the data. Null when absent or out of range; see <see cref="RawSignedDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? SignedDate => RawValues.ToDate(RawSignedDate);

        /// <summary>The three-letter country or region code of the storefront. (<c>storefront</c>)</summary>
        [JsonPropertyName("storefront")]
        public string? Storefront { get; set; }

        /// <summary>The Apple-defined storefront identifier. (<c>storefrontId</c>)</summary>
        [JsonPropertyName("storefrontId")]
        public string? StorefrontId { get; set; }

        /// <summary>The subscription group identifier. (<c>subscriptionGroupIdentifier</c>)</summary>
        [JsonPropertyName("subscriptionGroupIdentifier")]
        public string? SubscriptionGroupIdentifier { get; set; }

        /// <summary>Apple's ID for this transaction. (<c>transactionId</c>)</summary>
        [JsonPropertyName("transactionId")]
        public string? TransactionId { get; set; }

        /// <summary>Whether this is a purchase or a renewal. Raw value as sent (<c>transactionReason</c>).</summary>
        [JsonPropertyName("transactionReason")]
        public string? RawTransactionReason { get; set; }

        /// <summary>Whether this is a purchase or a renewal. Null when absent or not a known value; see <see cref="RawTransactionReason"/>.</summary>
        [JsonIgnore]
        public TransactionReason? TransactionReason => RawValues.ToEnum<TransactionReason>(RawTransactionReason);

        /// <summary>Product kind, for example consumable or auto-renewable subscription. Raw value as sent (<c>type</c>).</summary>
        [JsonPropertyName("type")]
        public string? RawType { get; set; }

        /// <summary>Product kind, for example consumable or auto-renewable subscription. Null when absent or not a known value; see <see cref="RawType"/>.</summary>
        [JsonIgnore]
        public ProductType? Type => RawValues.ToEnum<ProductType>(RawType);

        /// <summary>ID that ties a subscription's purchase events, renewals included, together across devices. (<c>webOrderLineItemId</c>)</summary>
        [JsonPropertyName("webOrderLineItemId")]
        public string? WebOrderLineItemId { get; set; }

        /// <summary>Extra details carried only by Advanced Commerce SKUs. (<c>advancedCommerceInfo</c>)</summary>
        [JsonPropertyName("advancedCommerceInfo")]
        public AdvancedCommerceTransactionInfo? AdvancedCommerceInfo { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
