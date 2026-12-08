#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apple.Receipt.Verificator.Models.AppStoreServer.Internal
{
    /// <summary>
    /// The response of Get Transaction Info.
    /// </summary>
    internal sealed class TransactionInfoResponse
    {
        /// <summary>Signed transaction information (JWS); not verified. (<c>signedTransactionInfo</c>)</summary>
        [JsonPropertyName("signedTransactionInfo")]
        public string? SignedTransactionInfo { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
