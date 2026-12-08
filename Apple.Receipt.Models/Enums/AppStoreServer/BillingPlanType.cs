#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>The billing plan of a subscription (<c>billingPlanType</c>, <c>renewalBillingPlanType</c>, <c>commitmentRenewalBillingPlanType</c>).</summary>
    public enum BillingPlanType
    {
        [EnumMember(Value = "BILLED_UPFRONT")] BilledUpfront,

        /// <summary><c>MONTHLY</c>: paid each month during a 12-month commitment.</summary>
        [EnumMember(Value = "MONTHLY")] Monthly
    }
}
