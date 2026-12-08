#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apple.Receipt.Verificator.Models.AppStoreServer.Internal
{
    /// <summary>
    /// The auto-renewable subscriptions of one subscription group.
    /// </summary>
    internal sealed class SubscriptionGroupIdentifierItem
    {
        /// <summary>The subscription group identifier. (<c>subscriptionGroupIdentifier</c>)</summary>
        [JsonPropertyName("subscriptionGroupIdentifier")]
        public string? SubscriptionGroupIdentifier { get; set; }

        /// <summary>The most recent signed transaction and renewal information of each subscription in the group. (<c>lastTransactions</c>)</summary>
        [JsonPropertyName("lastTransactions")]
        public IReadOnlyList<LastTransactionsItem>? LastTransactions { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
