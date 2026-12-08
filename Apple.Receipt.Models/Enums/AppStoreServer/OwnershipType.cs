#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>How the customer has access to the purchase (<c>inAppOwnershipType</c>).</summary>
    public enum OwnershipType
    {
        /// <summary><c>FAMILY_SHARED</c>: available to the customer through Family Sharing.</summary>
        [EnumMember(Value = "FAMILY_SHARED")] FamilyShared,

        /// <summary><c>PURCHASED</c>: the purchaser.</summary>
        [EnumMember(Value = "PURCHASED")] Purchased,

        /// <summary><c>ASSIGNED</c>: given to the customer by an organization or group.</summary>
        [EnumMember(Value = "ASSIGNED")] Assigned
    }
}
