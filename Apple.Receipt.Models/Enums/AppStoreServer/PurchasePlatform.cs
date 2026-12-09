#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>The platform of the original app purchase (<c>originalPlatform</c>).</summary>
    public enum PurchasePlatform
    {
        [EnumMember(Value = "iOS")] IOS,
        [EnumMember(Value = "macOS")] MacOS,
        [EnumMember(Value = "tvOS")] TvOS,
        [EnumMember(Value = "visionOS")] VisionOS
    }
}
