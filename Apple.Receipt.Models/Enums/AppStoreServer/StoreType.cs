#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>Which store the app came from (<c>storeType</c>).</summary>
    public enum StoreType
    {
        /// <summary><c>CONSUMER</c>: the App Store.</summary>
        [EnumMember(Value = "CONSUMER")] Consumer
    }
}
