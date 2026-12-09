#nullable enable

using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Apple.Receipt.Verificator.Services.Internal
{
    /// <summary>
    /// JSON settings for Apple's payloads: exact property names, numbers only as JSON numbers, bounded depth.
    /// </summary>
    internal static class AppStoreJson
    {
        public const int MaxDepth = 32;

        public static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            MaxDepth = MaxDepth,
            PropertyNameCaseInsensitive = false,
            NumberHandling = JsonNumberHandling.Strict,
            ReadCommentHandling = JsonCommentHandling.Disallow,
            AllowTrailingCommas = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        /// <summary>Deserializes a JSON object; throws <see cref="JsonException"/> for anything else, including a JSON null.</summary>
        public static T Deserialize<T>(ReadOnlySpan<byte> utf8Json) where T : class =>
            JsonSerializer.Deserialize<T>(utf8Json, Options) ?? throw new JsonException("The JSON value is null.");
    }
}
