#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>The reason for an Advanced Commerce refund (<c>refundReason</c>).</summary>
    public enum AdvancedCommerceRefundReason
    {
        [EnumMember(Value = "UNINTENDED_PURCHASE")] UnintendedPurchase,
        [EnumMember(Value = "FULFILLMENT_ISSUE")] FulfillmentIssue,
        [EnumMember(Value = "UNSATISFIED_WITH_PURCHASE")] UnsatisfiedWithPurchase,
        [EnumMember(Value = "LEGAL")] Legal,
        [EnumMember(Value = "OTHER")] Other,
        [EnumMember(Value = "MODIFY_ITEMS_REFUND")] ModifyItemsRefund,
        [EnumMember(Value = "SIMULATE_REFUND_DECLINE")] SimulateRefundDecline
    }
}
