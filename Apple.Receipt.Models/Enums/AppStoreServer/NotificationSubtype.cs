#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>Additional information about a version 2 notification (<c>subtype</c>).</summary>
    public enum NotificationSubtype
    {
        [EnumMember(Value = "ACCEPTED")] Accepted,
        [EnumMember(Value = "ACTIVE_TOKEN_REMINDER")] ActiveTokenReminder,
        [EnumMember(Value = "AUTO_RENEW_DISABLED")] AutoRenewDisabled,
        [EnumMember(Value = "AUTO_RENEW_ENABLED")] AutoRenewEnabled,
        [EnumMember(Value = "BILLING_RECOVERY")] BillingRecovery,
        [EnumMember(Value = "BILLING_RETRY")] BillingRetry,
        [EnumMember(Value = "CREATED")] Created,
        [EnumMember(Value = "DECREASE_QUANTITY")] DecreaseQuantity,
        [EnumMember(Value = "DOWNGRADE")] Downgrade,
        [EnumMember(Value = "FAILURE")] Failure,
        [EnumMember(Value = "GRACE_PERIOD")] GracePeriod,
        [EnumMember(Value = "INCREASE_QUANTITY")] IncreaseQuantity,
        [EnumMember(Value = "INITIAL_BUY")] InitialBuy,
        [EnumMember(Value = "PENDING")] Pending,
        [EnumMember(Value = "PRICE_INCREASE")] PriceIncrease,
        [EnumMember(Value = "PRODUCT_NOT_FOR_SALE")] ProductNotForSale,
        [EnumMember(Value = "RESUBSCRIBE")] Resubscribe,
        [EnumMember(Value = "SEATS")] Seats,
        [EnumMember(Value = "SUMMARY")] Summary,
        [EnumMember(Value = "UPGRADE")] Upgrade,
        [EnumMember(Value = "UNREPORTED")] Unreported,
        [EnumMember(Value = "VOLUNTARY")] Voluntary
    }
}
