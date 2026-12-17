#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading.Tasks;
using Apple.Receipt.Models.AppStoreServer;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Models.AppStoreServer;
using Apple.Receipt.Verificator.Modules;
using Apple.Receipt.Verificator.Services;
using Apple.Receipt.Verificator.Services.Internal;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    /// <summary>
    /// Sandbox credentials read from environment variables. The private key is read from the file named by
    /// <see cref="PrivateKeyPathVariable"/>; no value is ever written to test output.
    /// </summary>
    internal static class SandboxCredentials
    {
        public const string IssuerIdVariable = "APPLE_SANDBOX_ISSUER_ID";
        public const string KeyIdVariable = "APPLE_SANDBOX_KEY_ID";
        public const string BundleIdVariable = "APPLE_SANDBOX_BUNDLE_ID";
        public const string PrivateKeyPathVariable = "APPLE_SANDBOX_PRIVATE_KEY_PATH";
        public const string TransactionIdVariable = "APPLE_SANDBOX_TRANSACTION_ID";

        private static readonly string[] RequiredVariables = { IssuerIdVariable, KeyIdVariable, BundleIdVariable, PrivateKeyPathVariable };

        public static string BundleId => Get(BundleIdVariable)!;

        public static string TransactionId => Get(TransactionIdVariable)!;

        /// <summary>Why the sandbox tests cannot run on this machine; null when they can.</summary>
        public static string? SkipReason(bool requiresTransactionId)
        {
            var missing = RequiredVariables.Where(name => Get(name) is null).ToList();
            if (requiresTransactionId && Get(TransactionIdVariable) is null)
            {
                missing.Add(TransactionIdVariable);
            }

            return missing.Count == 0 ? null : "Sandbox credentials not set: " + string.Join(", ", missing) + ".";
        }

        public static void Configure(AppleReceiptVerificationSettings options)
        {
            options.VerificationType = AppleReceiptVerificationType.Sandbox;
            options.IssuerId = Get(IssuerIdVariable);
            options.KeyId = Get(KeyIdVariable);
            options.BundleId = Get(BundleIdVariable);
            options.PrivateKey = File.ReadAllText(Get(PrivateKeyPathVariable)!);
        }

        private static string? Get(string name)
        {
            var value = Environment.GetEnvironmentVariable(name);
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }

    /// <summary>A fact that runs only when the sandbox credentials are set in environment variables, and is skipped otherwise.</summary>
    public sealed class SandboxFactAttribute : FactAttribute
    {
        private bool _requiresTransactionId;

        public SandboxFactAttribute()
        {
            Skip = SandboxCredentials.SkipReason(false);
        }

        /// <summary>Whether the test also needs <c>APPLE_SANDBOX_TRANSACTION_ID</c>.</summary>
        public bool RequiresTransactionId
        {
            get => _requiresTransactionId;
            set
            {
                _requiresTransactionId = value;
                Skip = SandboxCredentials.SkipReason(value);
            }
        }
    }

    /// <summary>
    /// Calls Apple's sandbox App Store Server API with the developer's own credentials, through the public registration with
    /// the embedded Apple root certificate and online revocation checks.
    /// </summary>
    [Trait("Category", "Sandbox")]
    public sealed class SandboxTests : IDisposable
    {
        private const long ServerNotificationUrlNotFound = 4040007;
        private static readonly TimeSpan TestNotificationTimeout = TimeSpan.FromSeconds(30);
        private static readonly TimeSpan TestNotificationPollInterval = TimeSpan.FromSeconds(2);

        private readonly ServiceProvider _provider;
        private readonly IAppStoreVerificatorService _verificator;

        public SandboxTests()
        {
            _provider = new ServiceCollection()
                .RegisterAppleReceiptVerificator(SandboxCredentials.Configure)
                .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
            _verificator = _provider.GetRequiredService<IAppStoreVerificatorService>();
        }

        public void Dispose() => _provider.Dispose();

        [SandboxFact]
        public async Task TestNotification_IsSignedByApple_AndVerifies()
        {
            var tokens = _provider.GetRequiredService<BearerTokenGenerator>();
            using var http = new HttpClient { BaseAddress = AppleReceiptVerificationSettings.SandboxApiBaseAddress, Timeout = TestNotificationTimeout };

            string testNotificationToken;
            using (var request = Request(HttpMethod.Post, "inApps/v1/notifications/test", tokens))
            using (var response = await http.SendAsync(request))
            {
                var body = await response.Content.ReadAsStringAsync();
                if (!response.IsSuccessStatusCode)
                {
                    var hint = response.StatusCode == HttpStatusCode.Unauthorized
                        ? " The bearer token was rejected; check the issuer ID, key ID, key file and bundle ID."
                        : ErrorCode(body) == ServerNotificationUrlNotFound
                            ? " Set a sandbox App Store Server Notifications URL for the app in App Store Connect."
                            : string.Empty;
                    Assert.Fail("Request a Test Notification failed: " + Describe(response, body) + hint);
                }

                testNotificationToken = ReadString(body, "testNotificationToken")
                    ?? throw new InvalidOperationException("Request a Test Notification returned no testNotificationToken.");
            }

            string? signedPayload = null;
            var stopwatch = Stopwatch.StartNew();
            while (signedPayload is null)
            {
                using var request = Request(HttpMethod.Get, "inApps/v1/notifications/test/" + Uri.EscapeDataString(testNotificationToken), tokens);
                using var response = await http.SendAsync(request);
                var body = await response.Content.ReadAsStringAsync();
                if (response.StatusCode == HttpStatusCode.NotFound && stopwatch.Elapsed < TestNotificationTimeout)
                {
                    // The status is not available until Apple has tried to deliver the notification.
                    await Task.Delay(TestNotificationPollInterval);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    Assert.Fail("Get Test Notification Status failed: " + Describe(response, body));
                }

                signedPayload = ReadString(body, "signedPayload")
                    ?? throw new InvalidOperationException("Get Test Notification Status returned no signedPayload.");
            }

            var notification = _verificator.VerifyNotification(signedPayload);

            Assert.Equal(NotificationType.Test, notification.NotificationType);
            Assert.NotNull(notification.Data);
            Assert.Equal(AppStoreEnvironment.Sandbox, notification.Data!.Environment);
            Assert.Equal(SandboxCredentials.BundleId, notification.Data.BundleId);
        }

        [SandboxFact]
        public async Task UnknownTransaction_IsRejectedByApple_WithTheTokenAccepted()
        {
            var exception = await Assert.ThrowsAsync<AppStoreServerApiException>(() => _verificator.GetTransactionAsync("0"));

            Assert.True(
                exception.ApiError == ApiErrorCode.InvalidTransactionId || exception.ApiError == ApiErrorCode.TransactionIdNotFound,
                "Expected an invalid or unknown transaction error. " + exception.Message);
        }

        [SandboxFact(RequiresTransactionId = true)]
        public async Task Transaction_IsReturnedAndVerified()
        {
            var transaction = await _verificator.GetTransactionAsync(SandboxCredentials.TransactionId);

            Assert.True(transaction.TransactionId == SandboxCredentials.TransactionId || transaction.OriginalTransactionId == SandboxCredentials.TransactionId);
            Assert.Equal(SandboxCredentials.BundleId, transaction.BundleId);
            Assert.Equal(AppStoreEnvironment.Sandbox, transaction.Environment);
            Assert.NotNull(transaction.ProductId);
            Assert.NotNull(transaction.PurchaseDate);
        }

        [SandboxFact(RequiresTransactionId = true)]
        public async Task TransactionHistory_ContainsTheTransaction()
        {
            var transactions = new List<JWSTransactionDecodedPayload>();
            await foreach (var transaction in _verificator.GetTransactionHistoryAsync(SandboxCredentials.TransactionId))
            {
                transactions.Add(transaction);
            }

            Assert.Contains(transactions, t => t.TransactionId == SandboxCredentials.TransactionId);
            Assert.All(transactions, t => Assert.Equal(SandboxCredentials.BundleId, t.BundleId));
            Assert.All(transactions, t => Assert.Equal(AppStoreEnvironment.Sandbox, t.Environment));
        }

        [SandboxFact(RequiresTransactionId = true)]
        public async Task SubscriptionStatuses_AreReturnedAndVerified()
        {
            var transaction = await _verificator.GetTransactionAsync(SandboxCredentials.TransactionId);

            var statuses = await _verificator.GetSubscriptionStatusesAsync(SandboxCredentials.TransactionId);

            if (transaction.Type == ProductType.AutoRenewableSubscription)
            {
                Assert.Contains(statuses, s => s.Transaction.OriginalTransactionId == transaction.OriginalTransactionId);
                Assert.All(statuses, s => Assert.NotNull(s.Status));
            }

            Assert.All(statuses, s => Assert.Equal(SandboxCredentials.BundleId, s.Transaction.BundleId));
        }

        private static HttpRequestMessage Request(HttpMethod method, string path, BearerTokenGenerator tokens)
        {
            var request = new HttpRequestMessage(method, path);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.GetToken());
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            return request;
        }

        private static string Describe(HttpResponseMessage response, string body)
        {
            var description = "HTTP " + (int)response.StatusCode;
            var code = ErrorCode(body);
            if (code is not null)
            {
                description += ", error " + code;
            }

            var message = ReadString(body, "errorMessage");
            return message is null ? description + "." : description + ": " + message;
        }

        private static long? ErrorCode(string body)
        {
            var element = ReadProperty(body, "errorCode");
            return element?.ValueKind == JsonValueKind.Number && element.Value.TryGetInt64(out var code) ? code : null;
        }

        private static string? ReadString(string body, string name)
        {
            var element = ReadProperty(body, name);
            return element?.ValueKind == JsonValueKind.String ? element.Value.GetString() : null;
        }

        private static JsonElement? ReadProperty(string body, string name)
        {
            try
            {
                using var document = JsonDocument.Parse(body);
                return document.RootElement.ValueKind == JsonValueKind.Object && document.RootElement.TryGetProperty(name, out var value)
                    ? value.Clone()
                    : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
