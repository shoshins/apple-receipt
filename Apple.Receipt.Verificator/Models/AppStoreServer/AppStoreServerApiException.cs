#nullable enable

using System;
using System.Net;

namespace Apple.Receipt.Verificator.Models.AppStoreServer
{
    /// <summary>
    /// Thrown when an App Store Server API call fails with an error status or returns a response this library cannot read.
    /// Never contains the bearer token or the private key.
    /// </summary>
    public sealed class AppStoreServerApiException : Exception
    {
        /// <summary>Longest response body kept in <see cref="RawResponseBody"/>, in characters.</summary>
        public const int MaxRawResponseBodyLength = 4096;

        internal AppStoreServerApiException(
            string message,
            HttpStatusCode statusCode,
            long? errorCode = null,
            string? errorMessage = null,
            string? rawResponseBody = null,
            DateTimeOffset? retryAfter = null,
            string? rawRetryAfter = null,
            Exception? innerException = null)
            : base(message, innerException)
        {
            StatusCode = statusCode;
            ErrorCode = errorCode;
            ErrorMessage = errorMessage;
            RawResponseBody = rawResponseBody is not null && rawResponseBody.Length > MaxRawResponseBodyLength
                ? rawResponseBody.Substring(0, MaxRawResponseBodyLength)
                : rawResponseBody;
            RetryAfter = retryAfter;
            RawRetryAfter = rawRetryAfter;
        }

        /// <summary>The HTTP status code of the response.</summary>
        public HttpStatusCode StatusCode { get; }

        /// <summary>Apple's <c>errorCode</c>, when the response body contained one.</summary>
        public long? ErrorCode { get; }

        /// <summary><see cref="ErrorCode"/> as a known code; null when absent or not known to this library.</summary>
        public ApiErrorCode? ApiError =>
            ErrorCode is long code && Enum.IsDefined(typeof(ApiErrorCode), code) ? (ApiErrorCode)code : null;

        /// <summary>Apple's <c>errorMessage</c>, when the response body contained one.</summary>
        public string? ErrorMessage { get; }

        /// <summary>The start of the response body, at most <see cref="MaxRawResponseBodyLength"/> characters.</summary>
        public string? RawResponseBody { get; }

        /// <summary>
        /// For HTTP 429, when another request may be sent: the <c>Retry-After</c> header, which Apple documents as UNIX time in milliseconds;
        /// an HTTP date is also accepted. Null when the header is absent or in another format.
        /// </summary>
        public DateTimeOffset? RetryAfter { get; }

        /// <summary>The <c>Retry-After</c> header as received.</summary>
        public string? RawRetryAfter { get; }
    }
}
