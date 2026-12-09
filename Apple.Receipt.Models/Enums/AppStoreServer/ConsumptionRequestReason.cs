#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>Reason a customer gave for a refund request (<c>consumptionRequestReason</c>).</summary>
    public enum ConsumptionRequestReason
    {
        [EnumMember(Value = "UNINTENDED_PURCHASE")] UnintendedPurchase,
        [EnumMember(Value = "FULFILLMENT_ISSUE")] FulfillmentIssue,
        [EnumMember(Value = "UNSATISFIED_WITH_PURCHASE")] UnsatisfiedWithPurchase,
        [EnumMember(Value = "LEGAL")] Legal,
        [EnumMember(Value = "OTHER")] Other
    }
}
