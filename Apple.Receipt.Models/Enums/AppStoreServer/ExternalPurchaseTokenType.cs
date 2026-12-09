#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>Kind of custom link token used for an external purchase (<c>tokenType</c>).</summary>
    public enum ExternalPurchaseTokenType
    {
        [EnumMember(Value = "ACQUISITION")] Acquisition,
        [EnumMember(Value = "SERVICES")] Services,
        [EnumMember(Value = "CORE_TECHNOLOGY")] CoreTechnology
    }
}
