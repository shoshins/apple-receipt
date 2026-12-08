#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apple.Receipt.Verificator.Models.AppStoreServer.Internal
{
    /// <summary>
    /// The JSON body of an App Store Server API error response.
    /// </summary>
    internal sealed class ErrorPayload
    {
        /// <summary>Apple's numeric error code. (<c>errorCode</c>)</summary>
        [JsonPropertyName("errorCode")]
        public long? ErrorCode { get; set; }

        /// <summary>The error message. (<c>errorMessage</c>)</summary>
        [JsonPropertyName("errorMessage")]
        public string? ErrorMessage { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
