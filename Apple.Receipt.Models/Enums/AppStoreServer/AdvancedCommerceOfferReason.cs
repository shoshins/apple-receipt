#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>The reason for an Advanced Commerce offer (<c>reason</c>).</summary>
    public enum AdvancedCommerceOfferReason
    {
        [EnumMember(Value = "ACQUISITION")] Acquisition,
        [EnumMember(Value = "WIN_BACK")] WinBack,
        [EnumMember(Value = "RETENTION")] Retention
    }
}
