#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>The App Store environment that signed data comes from (<c>environment</c>, <c>receiptType</c>).</summary>
    public enum AppStoreEnvironment
    {
        [EnumMember(Value = "Sandbox")] Sandbox = 0,
        [EnumMember(Value = "Production")] Production = 1
    }
}
