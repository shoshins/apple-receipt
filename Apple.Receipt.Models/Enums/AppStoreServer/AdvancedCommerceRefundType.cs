#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>The type of an Advanced Commerce refund (<c>refundType</c>).</summary>
    public enum AdvancedCommerceRefundType
    {
        [EnumMember(Value = "FULL")] Full,
        [EnumMember(Value = "PRORATED")] Prorated,
        [EnumMember(Value = "CUSTOM")] Custom
    }
}
