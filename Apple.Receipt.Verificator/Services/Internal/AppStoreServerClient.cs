#nullable enable

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Apple.Receipt.Models.AppStoreServer;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Models.AppStoreServer.Internal;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Models.AppStoreServer;

namespace Apple.Receipt.Verificator.Services.Internal
{
    /// <summary>
    /// Client for the App Store Server API on <see cref="HttpClient"/>. Sends every request with a new bearer token to the API host of the
    /// configured environment only; there is no fallback to another environment and no retry. Methods throw <see cref="AppStoreServerApiException"/>
    /// for error responses; the verified methods also throw <see cref="VerificationException"/>. Thread-safe.
    /// </summary>
    internal sealed class AppStoreServerClient
    {
        /// <summary>Name of the <see cref="IHttpClientFactory"/> client used by the dependency injection registration.</summary>
        public const string HttpClientName = "Apple.Receipt.Verificator.AppStoreServerClient";

        /// <summary>Largest response body read, in bytes.</summary>
        public const int DefaultMaxResponseBytes = 4 * 1024 * 1024;

        private static readonly ProductInfoHeaderValue UserAgent = new ProductInfoHeaderValue(new ProductHeaderValue("Apple.Receipt.Verificator"));
        private static readonly MediaTypeWithQualityHeaderValue AcceptJson = new MediaTypeWithQualityHeaderValue("application/json");

        private readonly Func<HttpClient> _httpClient;
        private readonly SignedDataVerifier _verifier;
        private readonly BearerTokenGenerator _tokenProvider;
        private readonly Uri _baseAddress;

        /// <summary>
        /// Creates a client that sends requests through <paramref name="httpClient"/>. The host comes from <paramref name="options"/>,
        /// not from <see cref="HttpClient.BaseAddress"/>.
        /// </summary>
        public AppStoreServerClient(HttpClient httpClient, SignedDataVerifier verifier, BearerTokenGenerator tokenProvider, AppleReceiptVerificationSettings options)
            : this(ReturnClient(httpClient), verifier, tokenProvider, options)
        {
        }

        internal AppStoreServerClient(Func<HttpClient> httpClient, SignedDataVerifier verifier, BearerTokenGenerator tokenProvider, AppleReceiptVerificationSettings options)
        {
            _httpClient = httpClient;
            _verifier = verifier ?? throw new ArgumentNullException(nameof(verifier));
            _tokenProvider = tokenProvider ?? throw new ArgumentNullException(nameof(tokenProvider));
            if (options is null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (!Enum.IsDefined(typeof(AppleReceiptVerificationType), options.VerificationType))
            {
                throw new ArgumentException($"Invalid {nameof(AppleReceiptVerificationSettings)}: {nameof(AppleReceiptVerificationSettings.VerificationType)} must be {nameof(AppleReceiptVerificationType.Production)} or {nameof(AppleReceiptVerificationType.Sandbox)}.", nameof(options));
            }

            var baseAddress = options.GetApiBaseAddress();
            if (!baseAddress.IsAbsoluteUri || baseAddress.Scheme != Uri.UriSchemeHttps)
            {
                throw new ArgumentException($"Invalid {nameof(AppleReceiptVerificationSettings)}: {nameof(AppleReceiptVerificationSettings.ApiBaseAddress)} must be an absolute https address.", nameof(options));
            }

            _baseAddress = baseAddress.AbsolutePath.EndsWith("/", StringComparison.Ordinal) ? baseAddress : new Uri(baseAddress.AbsoluteUri + "/");
        }

        internal int MaxResponseBytes { get; set; } = DefaultMaxResponseBytes;

        /// <summary>Get Transaction Info: <c>GET /inApps/v1/transactions/{transactionId}</c>. The signed transaction is not verified.</summary>
        public Task<TransactionInfoResponse> GetTransactionInfoAsync(string transactionId, CancellationToken cancellationToken = default) =>
            SendAsync<TransactionInfoResponse>("inApps/v1/transactions/" + PathSegment(transactionId, nameof(transactionId)), null, cancellationToken);

        /// <summary>One page of Get Transaction History; pass the <c>revision</c> of the previous page to get the next one. Not verified.</summary>
        public Task<HistoryResponse> GetTransactionHistoryAsync(string transactionId, TransactionHistoryRequest? request = null, string? revision = null, CancellationToken cancellationToken = default) =>
            SendAsync<HistoryResponse>(
                "inApps/v2/history/" + PathSegment(transactionId, nameof(transactionId)),
                (request ?? new TransactionHistoryRequest()).ToQuery(revision),
                cancellationToken);

        /// <summary>Every page of Get Transaction History, following <c>revision</c> while <c>hasMore</c> is true. Not verified.</summary>
        public async IAsyncEnumerable<HistoryResponse> GetTransactionHistoryPagesAsync(string transactionId, TransactionHistoryRequest? request = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            string? revision = null;
            var seenRevisions = new HashSet<string>(StringComparer.Ordinal);
            while (true)
            {
                var page = await GetTransactionHistoryAsync(transactionId, request, revision, cancellationToken).ConfigureAwait(false);
                yield return page;
                if (page.HasMore != true)
                {
                    yield break;
                }

                if (string.IsNullOrEmpty(page.Revision) || !seenRevisions.Add(page.Revision!))
                {
                    throw new AppStoreServerApiException("The transaction history response has more transactions but no new revision token.", HttpStatusCode.OK);
                }

                revision = page.Revision;
            }
        }

        /// <summary>Get All Subscription Statuses: <c>GET /inApps/v1/subscriptions/{transactionId}</c>. The signed data is not verified.</summary>
        public Task<StatusResponse> GetAllSubscriptionStatusesAsync(string transactionId, IEnumerable<SubscriptionStatus>? statuses = null, CancellationToken cancellationToken = default)
        {
            var query = new List<KeyValuePair<string, string>>();
            foreach (var status in statuses ?? Enumerable.Empty<SubscriptionStatus>())
            {
                if (!Enum.IsDefined(typeof(SubscriptionStatus), status))
                {
                    throw new ArgumentOutOfRangeException(nameof(statuses), status, "Undefined subscription status.");
                }

                query.Add(new KeyValuePair<string, string>("status", ((int)status).ToString(CultureInfo.InvariantCulture)));
            }

            return SendAsync<StatusResponse>("inApps/v1/subscriptions/" + PathSegment(transactionId, nameof(transactionId)), query, cancellationToken);
        }

        /// <summary>Its <c>transactionId</c> or <c>originalTransactionId</c> must equal <paramref name="transactionId"/>.</summary>
        public async Task<JWSTransactionDecodedPayload> GetTransactionAsync(string transactionId, CancellationToken cancellationToken = default)
        {
            var response = await GetTransactionInfoAsync(transactionId, cancellationToken).ConfigureAwait(false);
            var transaction = _verifier.VerifyAndDecodeTransaction(response.SignedTransactionInfo ?? string.Empty);
            if (!string.Equals(transaction.TransactionId, transactionId, StringComparison.Ordinal)
                && !string.Equals(transaction.OriginalTransactionId, transactionId, StringComparison.Ordinal))
            {
                throw new VerificationException(VerificationFailure.InvalidPayload, "The returned transaction is not the requested one.");
            }

            return transaction;
        }

        public async IAsyncEnumerable<JWSTransactionDecodedPayload> GetTransactionsAsync(string transactionId, TransactionHistoryRequest? request = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await foreach (var page in GetTransactionHistoryPagesAsync(transactionId, request, cancellationToken).ConfigureAwait(false))
            {
                foreach (var signedTransaction in page.SignedTransactions ?? Array.Empty<string>())
                {
                    yield return _verifier.VerifyAndDecodeTransaction(signedTransaction ?? string.Empty);
                }
            }
        }

        /// <summary>
        /// Renewal information and the item's <c>originalTransactionId</c>, when present, must have the same original transaction
        /// identifier as the verified transaction.
        /// </summary>
        public async Task<IReadOnlyList<VerifiedSubscriptionStatus>> GetSubscriptionStatusesAsync(string transactionId, IEnumerable<SubscriptionStatus>? statuses = null, CancellationToken cancellationToken = default)
        {
            var response = await GetAllSubscriptionStatusesAsync(transactionId, statuses, cancellationToken).ConfigureAwait(false);
            var result = new List<VerifiedSubscriptionStatus>();
            foreach (var group in response.Data ?? Array.Empty<SubscriptionGroupIdentifierItem>())
            {
                foreach (var item in group?.LastTransactions ?? Array.Empty<LastTransactionsItem>())
                {
                    if (item is null)
                    {
                        continue;
                    }

                    var transaction = _verifier.VerifyAndDecodeTransaction(item.SignedTransactionInfo ?? string.Empty);
                    if (item.OriginalTransactionId is not null && !string.Equals(item.OriginalTransactionId, transaction.OriginalTransactionId, StringComparison.Ordinal))
                    {
                        throw new VerificationException(VerificationFailure.InvalidPayload, "The response's original transaction identifier does not match its signed transaction.");
                    }

                    var renewalInfo = item.SignedRenewalInfo is null ? null : _verifier.VerifyAndDecodeRenewalInfo(item.SignedRenewalInfo);

                    // Renewal information has no bundle ID; tie it to the verified transaction of the same subscription.
                    if (renewalInfo is not null && !string.Equals(renewalInfo.OriginalTransactionId, transaction.OriginalTransactionId, StringComparison.Ordinal))
                    {
                        throw new VerificationException(VerificationFailure.InvalidPayload, "The renewal information belongs to a different subscription than its transaction.");
                    }

                    result.Add(new VerifiedSubscriptionStatus(group!.SubscriptionGroupIdentifier, item, transaction, renewalInfo));
                }
            }

            return result;
        }

        private async Task<T> SendAsync<T>(string path, IReadOnlyList<KeyValuePair<string, string>>? query, CancellationToken cancellationToken) where T : class
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, BuildUri(path, query));
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _tokenProvider.GetToken());
            request.Headers.Accept.Add(AcceptJson);
            request.Headers.UserAgent.Add(UserAgent);

            var httpClient = _httpClient();

            // HttpClient.Timeout does not apply to reading the body after ResponseHeadersRead, so the same limit covers the whole call here.
            var timeout = httpClient.Timeout;
            using var timeoutSource = timeout == Timeout.InfiniteTimeSpan ? null : CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource?.CancelAfter(timeout);
            var token = timeoutSource?.Token ?? cancellationToken;

            try
            {
                using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
                var (body, complete) = await ReadBodyAsync(response.Content, token).ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    throw CreateError(response, body, complete);
                }

                if (!complete)
                {
                    throw new AppStoreServerApiException($"The response is larger than {MaxResponseBytes} bytes.", response.StatusCode);
                }

                try
                {
                    return AppStoreJson.Deserialize<T>(body);
                }
                catch (JsonException exception)
                {
                    throw new AppStoreServerApiException("The response is not the expected JSON.", response.StatusCode, rawResponseBody: Preview(body), innerException: exception);
                }
            }
            catch (OperationCanceledException exception) when (cancellationToken.IsCancellationRequested && exception.CancellationToken != cancellationToken)
            {
                throw new OperationCanceledException(exception.Message, exception, cancellationToken);
            }
            catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested && timeoutSource is not null
                && timeoutSource.IsCancellationRequested && exception.InnerException is not TimeoutException)
            {
                throw new TaskCanceledException(
                    $"The App Store Server API request did not complete within the HttpClient timeout of {timeout.TotalSeconds.ToString(CultureInfo.InvariantCulture)} seconds.",
                    new TimeoutException(exception.Message, exception));
            }
        }

        private Uri BuildUri(string path, IReadOnlyList<KeyValuePair<string, string>>? query)
        {
            var builder = new StringBuilder(path);
            if (query is not null)
            {
                for (var i = 0; i < query.Count; i++)
                {
                    builder.Append(i == 0 ? '?' : '&')
                        .Append(Uri.EscapeDataString(query[i].Key))
                        .Append('=')
                        .Append(Uri.EscapeDataString(query[i].Value));
                }
            }

            return new Uri(_baseAddress, builder.ToString());
        }

        private static string PathSegment(string value, string parameterName)
        {
            if (string.IsNullOrEmpty(value) || value == "." || value == "..")
            {
                throw new ArgumentException("A transaction identifier is required.", parameterName);
            }

            return Uri.EscapeDataString(value);
        }

        private async Task<(byte[] Body, bool Complete)> ReadBodyAsync(HttpContent? content, CancellationToken cancellationToken)
        {
            if (content is null)
            {
                return (Array.Empty<byte>(), true);
            }

            if (content.Headers.ContentLength > MaxResponseBytes)
            {
                return (Array.Empty<byte>(), false);
            }

            using var stream = await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            using var buffer = new MemoryStream();
            var chunk = new byte[16 * 1024];
            int read;
            while ((read = await stream.ReadAsync(chunk.AsMemory(), cancellationToken).ConfigureAwait(false)) > 0)
            {
                if (buffer.Length + read > MaxResponseBytes)
                {
                    await buffer.WriteAsync(chunk.AsMemory(0, (int)(MaxResponseBytes - buffer.Length)), cancellationToken).ConfigureAwait(false);
                    return (buffer.ToArray(), false);
                }

                await buffer.WriteAsync(chunk.AsMemory(0, read), cancellationToken).ConfigureAwait(false);
            }

            return (buffer.ToArray(), true);
        }

        private static AppStoreServerApiException CreateError(HttpResponseMessage response, byte[] body, bool complete)
        {
            long? errorCode = null;
            string? errorMessage = null;
            if (complete && body.Length > 0)
            {
                try
                {
                    var payload = AppStoreJson.Deserialize<ErrorPayload>(body);
                    errorCode = payload.ErrorCode;
                    errorMessage = payload.ErrorMessage;
                }
                catch (JsonException)
                {
                }
            }

            string? rawRetryAfter = null;
            DateTimeOffset? retryAfter = null;
            if (response.Headers.NonValidated.TryGetValues("Retry-After", out var values))
            {
                rawRetryAfter = values.FirstOrDefault();
                retryAfter = ParseRetryAfter(rawRetryAfter);
            }

            var status = (int)response.StatusCode;
            var message = new StringBuilder();
            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                message.Append("The App Store Server API rejected the bearer token (HTTP 401). Check IssuerId, KeyId, PrivateKey and BundleId: the key must be an active In-App Purchase key of the issuer, and BundleId the app's bundle ID.");
            }
            else
            {
                message.Append("The App Store Server API returned HTTP ").Append(status.ToString(CultureInfo.InvariantCulture));
                if (response.StatusCode == (HttpStatusCode)429)
                {
                    message.Append(" (rate limit exceeded)");
                }

                message.Append('.');
            }

            if (errorCode is not null)
            {
                message.Append(" Error ").Append(errorCode.Value.ToString(CultureInfo.InvariantCulture));
                if (!string.IsNullOrEmpty(errorMessage))
                {
                    message.Append(": ").Append(errorMessage);
                }

                message.Append('.');
            }

            if (!complete)
            {
                message.Append(" The response body was too large to read completely.");
            }

            return new AppStoreServerApiException(message.ToString(), response.StatusCode, errorCode, errorMessage, Preview(body), retryAfter, rawRetryAfter);
        }

        internal static DateTimeOffset? ParseRetryAfter(string? raw)
        {
            if (raw is null)
            {
                return null;
            }

            var trimmed = raw.Trim();
            if (trimmed.Length > 0 && trimmed.All(c => c >= '0' && c <= '9'))
            {
                // Apple documents Retry-After as UNIX time in milliseconds.
                return long.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out var milliseconds) ? FromUnixMilliseconds(milliseconds) : null;
            }

            return DateTimeOffset.TryParseExact(trimmed, "r", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date) ? date : null;
        }

        private static DateTimeOffset? FromUnixMilliseconds(long milliseconds)
        {
            try
            {
                return DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
            }
            catch (ArgumentOutOfRangeException)
            {
                return null;
            }
        }

        private static string? Preview(byte[] body)
        {
            if (body.Length == 0)
            {
                return null;
            }

            var length = Math.Min(body.Length, AppStoreServerApiException.MaxRawResponseBodyLength * 4);
            return Encoding.UTF8.GetString(body, 0, length);
        }

        private static Func<HttpClient> ReturnClient(HttpClient httpClient)
        {
            if (httpClient is null)
            {
                throw new ArgumentNullException(nameof(httpClient));
            }

            return () => httpClient;
        }
    }
}
