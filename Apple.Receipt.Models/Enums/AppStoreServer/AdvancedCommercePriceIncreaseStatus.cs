#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>The status of an Advanced Commerce price increase (<c>status</c> of <c>priceIncreaseInfo</c>).</summary>
    public enum AdvancedCommercePriceIncreaseStatus
    {
        [EnumMember(Value = "SCHEDULED")] Scheduled,
        [EnumMember(Value = "PENDING")] Pending,
        [EnumMember(Value = "ACCEPTED")] Accepted
    }
}
