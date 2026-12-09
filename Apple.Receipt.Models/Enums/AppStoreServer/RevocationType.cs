#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>The type of a refund or revocation (<c>revocationType</c>).</summary>
    public enum RevocationType
    {
        [EnumMember(Value = "REFUND_FULL")] RefundFull,
        [EnumMember(Value = "REFUND_PRORATED")] RefundProrated,
        [EnumMember(Value = "FAMILY_REVOKE")] FamilyRevoke,
        [EnumMember(Value = "ASSIGNMENT_REVOKE")] AssignmentRevoke
    }
}
