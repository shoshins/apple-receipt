#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>Why a subscription period has an extra transaction (<c>additionalTransactionReason</c>).</summary>
    public enum AdditionalTransactionReason
    {
        /// <summary><c>SEAT_ADDITION</c>: the group purchaser added seats.</summary>
        [EnumMember(Value = "SEAT_ADDITION")] SeatAddition
    }
}
