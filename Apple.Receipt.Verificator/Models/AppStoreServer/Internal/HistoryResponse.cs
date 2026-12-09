#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Services.Internal;

namespace Apple.Receipt.Verificator.Models.AppStoreServer.Internal
{
    /// <summary>
    /// One page of the response of Get Transaction History.
    /// </summary>
    internal sealed class HistoryResponse
    {
        /// <summary>The app's Apple ID, the number the App Store assigns to it. (<c>appAppleId</c>)</summary>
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

        /// <summary>Whether more transactions are available with <c>revision</c>. (<c>hasMore</c>)</summary>
        [JsonPropertyName("hasMore")]
        public bool? HasMore { get; set; }

        /// <summary>The token to request the next page. (<c>revision</c>)</summary>
        [JsonPropertyName("revision")]
        public string? Revision { get; set; }

        /// <summary>Signed transactions (JWS); not verified. (<c>signedTransactions</c>)</summary>
        [JsonPropertyName("signedTransactions")]
        public IReadOnlyList<string>? SignedTransactions { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
