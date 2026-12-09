#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// A partner or creator of an Advanced Commerce item.
    /// </summary>
    public sealed class AdvancedCommercePartner
    {
        /// <summary>The partner identifier. (<c>id</c>)</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        /// <summary>The partner name. (<c>name</c>)</summary>
        [JsonPropertyName("name")]
        public string? Name { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
