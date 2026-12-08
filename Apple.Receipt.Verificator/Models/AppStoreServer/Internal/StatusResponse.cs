#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Services.Internal;

namespace Apple.Receipt.Verificator.Models.AppStoreServer.Internal
{
    /// <summary>
    /// The response of Get All Subscription Statuses.
    /// </summary>
    internal sealed class StatusResponse
    {
        /// <summary>The subscriptions, grouped by subscription group. (<c>data</c>)</summary>
        [JsonPropertyName("data")]
        public IReadOnlyList<SubscriptionGroupIdentifierItem>? Data { get; set; }

        /// <summary>The server environment. Raw value as sent (<c>environment</c>).</summary>
        [JsonPropertyName("environment")]
        public string? RawEnvironment { get; set; }

        /// <summary>The server environment. Null when absent or not a known value; see <see cref="RawEnvironment"/>.</summary>
        [JsonIgnore]
        public AppStoreEnvironment? Environment => RawValues.ToEnum<AppStoreEnvironment>(RawEnvironment);

        /// <summary>The app's Apple ID, the number the App Store assigns to it. (<c>appAppleId</c>)</summary>
        [JsonPropertyName("appAppleId")]
        public long? AppAppleId { get; set; }

        /// <summary>Bundle ID of the app the data belongs to. (<c>bundleId</c>)</summary>
        [JsonPropertyName("bundleId")]
        public string? BundleId { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
