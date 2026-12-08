#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>Who hosts the invitations of a multiseat subscription (<c>invitationManagement</c>).</summary>
    public enum InvitationManagement
    {
        [EnumMember(Value = "APPLE")] Apple,
        [EnumMember(Value = "DEVELOPER")] Developer
    }
}
