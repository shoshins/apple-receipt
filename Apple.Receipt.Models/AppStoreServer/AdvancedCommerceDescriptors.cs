#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// Customer-facing name and description of an Advanced Commerce purchase.
    /// </summary>
    public sealed class AdvancedCommerceDescriptors
    {
        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("displayName")]
        public string? DisplayName { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
