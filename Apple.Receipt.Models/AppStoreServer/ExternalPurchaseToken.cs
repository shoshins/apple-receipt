#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// The <c>externalPurchaseToken</c> object of a notification.
    /// </summary>
    public sealed class ExternalPurchaseToken
    {
        /// <summary>Apple's ID for this token. Sandbox tokens start with <c>SANDBOX</c>. (<c>externalPurchaseId</c>)</summary>
        [JsonPropertyName("externalPurchaseId")]
        public string? ExternalPurchaseId { get; set; }

        /// <summary>When the token was created. Raw value: UNIX time in milliseconds (<c>tokenCreationDate</c>).</summary>
        [JsonPropertyName("tokenCreationDate")]
        public long? RawTokenCreationDate { get; set; }

        /// <summary>When the token was created. Null when absent or out of range; see <see cref="RawTokenCreationDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? TokenCreationDate => RawValues.ToDate(RawTokenCreationDate);

        /// <summary>The app's Apple ID, the number the App Store assigns to it. (<c>appAppleId</c>)</summary>
        [JsonPropertyName("appAppleId")]
        public long? AppAppleId { get; set; }

        /// <summary>Bundle ID of the app the data belongs to. (<c>bundleId</c>)</summary>
        [JsonPropertyName("bundleId")]
        public string? BundleId { get; set; }

        /// <summary>Expiry time of the token; set for custom link tokens only. Raw value: UNIX time in milliseconds (<c>tokenExpirationDate</c>).</summary>
        [JsonPropertyName("tokenExpirationDate")]
        public long? RawTokenExpirationDate { get; set; }

        /// <summary>Expiry time of the token; set for custom link tokens only. Null when absent or out of range; see <see cref="RawTokenExpirationDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? TokenExpirationDate => RawValues.ToDate(RawTokenExpirationDate);

        /// <summary>The custom link token type. Raw value as sent (<c>tokenType</c>).</summary>
        [JsonPropertyName("tokenType")]
        public string? RawTokenType { get; set; }

        /// <summary>The custom link token type. Null when absent or not a known value; see <see cref="RawTokenType"/>.</summary>
        [JsonIgnore]
        public ExternalPurchaseTokenType? TokenType => RawValues.ToEnum<ExternalPurchaseTokenType>(RawTokenType);

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
