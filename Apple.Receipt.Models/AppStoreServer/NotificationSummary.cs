#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// The <c>summary</c> object of a notification about extending renewal dates for all eligible subscribers.
    /// </summary>
    public sealed class NotificationSummary
    {
        /// <summary>The identifier of the renewal-date extension request. Raw value as sent (<c>requestIdentifier</c>).</summary>
        [JsonPropertyName("requestIdentifier")]
        public string? RawRequestIdentifier { get; set; }

        /// <summary>The identifier of the renewal-date extension request. Null when absent or not a UUID; see <see cref="RawRequestIdentifier"/>.</summary>
        [JsonIgnore]
        public Guid? RequestIdentifier => RawValues.ToGuid(RawRequestIdentifier);

        /// <summary>The server environment. Raw value as sent (<c>environment</c>).</summary>
        [JsonPropertyName("environment")]
        public string? RawEnvironment { get; set; }

        /// <summary>The server environment. Null when absent or not a known value; see <see cref="RawEnvironment"/>.</summary>
        [JsonIgnore]
        public AppStoreEnvironment? Environment => RawValues.ToEnum<AppStoreEnvironment>(RawEnvironment);

        /// <summary>The app's Apple ID, the number the App Store assigns to it; absent in the sandbox. (<c>appAppleId</c>)</summary>
        [JsonPropertyName("appAppleId")]
        public long? AppAppleId { get; set; }

        /// <summary>Bundle ID of the app the data belongs to. (<c>bundleId</c>)</summary>
        [JsonPropertyName("bundleId")]
        public string? BundleId { get; set; }

        /// <summary>The product identifier of the subscription. (<c>productId</c>)</summary>
        [JsonPropertyName("productId")]
        public string? ProductId { get; set; }

        /// <summary>The storefront country codes the extension was limited to. (<c>storefrontCountryCodes</c>)</summary>
        [JsonPropertyName("storefrontCountryCodes")]
        public IReadOnlyList<string>? StorefrontCountryCodes { get; set; }

        /// <summary>The number of subscriptions that were not extended. (<c>failedCount</c>)</summary>
        [JsonPropertyName("failedCount")]
        public long? FailedCount { get; set; }

        /// <summary>The number of subscriptions that were extended. (<c>succeededCount</c>)</summary>
        [JsonPropertyName("succeededCount")]
        public long? SucceededCount { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
