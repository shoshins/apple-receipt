#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// The <c>appData</c> object of a notification. The nested signed string is not verified; use <c>IAppStoreVerificatorService</c> (Apple.Receipt.Verificator) to verify and decode it.
    /// </summary>
    public sealed class NotificationAppData
    {
        /// <summary>The app's Apple ID, the number the App Store assigns to it; absent in the sandbox. (<c>appAppleId</c>)</summary>
        [JsonPropertyName("appAppleId")]
        public long? AppAppleId { get; set; }

        /// <summary>Bundle ID of the app the data belongs to. (<c>bundleId</c>)</summary>
        [JsonPropertyName("bundleId")]
        public string? BundleId { get; set; }

        /// <summary>The server environment. Raw value as sent (<c>environment</c>).</summary>
        [JsonPropertyName("environment")]
        public string? RawEnvironment { get; set; }

        /// <summary>The server environment. Null when absent or not a known value; see <see cref="RawEnvironment"/>.</summary>
        [JsonIgnore]
        public AppStoreEnvironment? Environment => RawValues.ToEnum<AppStoreEnvironment>(RawEnvironment);

        /// <summary>Signed app transaction information (JWS); not verified. (<c>signedAppTransactionInfo</c>)</summary>
        [JsonPropertyName("signedAppTransactionInfo")]
        public string? SignedAppTransactionInfo { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
