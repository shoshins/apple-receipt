#nullable enable

using System;
using System.Text.Json;

namespace Apple.Receipt.Verificator.Services.Internal
{
    /// <summary>
    /// Header and payload of signed data whose certificate chain and signature have been verified.
    /// </summary>
    internal sealed class VerifiedSignedData
    {
        internal VerifiedSignedData(JsonElement header, JsonElement payload, byte[] payloadUtf8, DateTimeOffset validationTime)
        {
            Header = header;
            Payload = payload;
            _payloadUtf8 = payloadUtf8;
            ValidationTime = validationTime;
        }

        private readonly byte[] _payloadUtf8;

        /// <summary>The decoded JWS header (a JSON object with <c>alg</c> and <c>x5c</c>).</summary>
        public JsonElement Header { get; }

        /// <summary>The decoded payload, always a JSON object.</summary>
        public JsonElement Payload { get; }

        /// <summary>The payload as the exact UTF-8 JSON bytes that were signed, for deserializing into typed models.</summary>
        public ReadOnlyMemory<byte> PayloadUtf8 => _payloadUtf8;

        /// <summary>The time at which the certificate chain was validated: the signing date when online checks are off, otherwise the current time.</summary>
        public DateTimeOffset ValidationTime { get; }
    }
}
