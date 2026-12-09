#nullable enable

using System.Runtime.Serialization;
using Apple.Receipt.Models.AppStoreServer;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>The type of a version 2 notification (<c>notificationType</c>).</summary>
    public enum NotificationType
    {
        [EnumMember(Value = "CONSUMPTION_REQUEST")] ConsumptionRequest,
        [EnumMember(Value = "DID_CHANGE_RENEWAL_PREF")] DidChangeRenewalPref,
        [EnumMember(Value = "DID_CHANGE_RENEWAL_STATUS")] DidChangeRenewalStatus,
        [EnumMember(Value = "DID_FAIL_TO_RENEW")] DidFailToRenew,
        [EnumMember(Value = "DID_RENEW")] DidRenew,
        [EnumMember(Value = "EXPIRED")] Expired,
        [EnumMember(Value = "EXTERNAL_PURCHASE_TOKEN")] ExternalPurchaseToken,
        [EnumMember(Value = "GRACE_PERIOD_EXPIRED")] GracePeriodExpired,
        [EnumMember(Value = "METADATA_UPDATE")] MetadataUpdate,
        [EnumMember(Value = "MIGRATION")] Migration,
        [EnumMember(Value = "OFFER_REDEEMED")] OfferRedeemed,
        [EnumMember(Value = "ONE_TIME_CHARGE")] OneTimeCharge,
        [EnumMember(Value = "PRICE_CHANGE")] PriceChange,
        [EnumMember(Value = "PRICE_INCREASE")] PriceIncrease,
        [EnumMember(Value = "REFUND")] Refund,
        [EnumMember(Value = "REFUND_DECLINED")] RefundDeclined,
        [EnumMember(Value = "REFUND_REVERSED")] RefundReversed,
        [EnumMember(Value = "RENEWAL_EXTENDED")] RenewalExtended,
        [EnumMember(Value = "RENEWAL_EXTENSION")] RenewalExtension,
        [EnumMember(Value = "RESCIND_CONSENT")] RescindConsent,
        [EnumMember(Value = "REVOKE")] Revoke,
        [EnumMember(Value = "SUBSCRIBED")] Subscribed,
        [EnumMember(Value = "TEST")] Test,
        [EnumMember(Value = "UNCLAIM_SEATS")] UnclaimSeats
    }
}
