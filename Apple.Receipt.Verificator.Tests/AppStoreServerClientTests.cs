#nullable enable

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Models.AppStoreServer.Internal;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Models.AppStoreServer;
using Apple.Receipt.Verificator.Services.Internal;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    public class AppStoreServerClientTests : IDisposable
    {
        private const string IssuerId = "0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0";
        private const string KeyId = "TESTKEY001";

        private readonly TestChain _chain = TestChain.Create();
        private readonly ECDsa _apiKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        private readonly FakeTimeProvider _time = new FakeTimeProvider(TestPki.Now);
        private readonly List<IDisposable> _disposables = new List<IDisposable>();

        public void Dispose()
        {
            foreach (var disposable in _disposables)
            {
                disposable.Dispose();
            }

            _apiKey.Dispose();
            _chain.Dispose();
        }

        private AppleReceiptVerificationSettings Options(AppleReceiptVerificationType environment) => new AppleReceiptVerificationSettings
        {
            IssuerId = IssuerId,
            KeyId = KeyId,
            BundleId = TestData.BundleId,
            PrivateKey = _apiKey.ExportPkcs8PrivateKeyPem(),
            VerificationType = environment,
            AppAppleId = TestData.AppAppleId,
            EnableOnlineChecks = false,
            TrustedRootCertificates = new List<byte[]> { _chain.Root.Der }
        };

        private AppStoreServerClient Client(FakeHttpMessageHandler handler, AppleReceiptVerificationType environment = AppleReceiptVerificationType.Sandbox, Action<AppleReceiptVerificationSettings>? configure = null, TimeSpan? timeout = null)
        {
            var options = Options(environment);
            configure?.Invoke(options);
            var verifier = VerifierFactory.Create(_chain.Root.Der, environment, TestData.AppAppleId, timeProvider: _time);
            var tokens = new BearerTokenGenerator(options, _time);
            var httpClient = new HttpClient(handler);
            if (timeout.HasValue)
            {
                httpClient.Timeout = timeout.Value;
            }

            _disposables.Add(verifier);
            _disposables.Add(tokens);
            _disposables.Add(httpClient);
            return new AppStoreServerClient(httpClient, verifier, tokens, options);
        }

        private string SignedTransaction(string transactionId, string environment = "Sandbox", string bundleId = TestData.BundleId) =>
            _chain.Sign(TestData.Edit(TestData.Read("transaction.json"), root =>
            {
                root["transactionId"] = transactionId;
                root["environment"] = environment;
                root["bundleId"] = bundleId;
            }));

        private string SignedRenewalInfo(string originalTransactionId = "2000000100", string environment = "Sandbox") =>
            _chain.Sign(TestData.Edit(TestData.Read("renewal-info.json"), root =>
            {
                root["originalTransactionId"] = originalTransactionId;
                root["environment"] = environment;
            }));

        private static string TransactionInfoJson(string signed) => new JsonObject { ["signedTransactionInfo"] = signed }.ToJsonString();

        // Requests.

        [Fact]
        public async Task GetTransactionInfo_SendsAuthenticatedGetToTheSandboxHost()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TransactionInfoJson("abc")));
            var client = Client(handler);

            var response = await client.GetTransactionInfoAsync("2000000101");

            Assert.Equal("abc", response.SignedTransactionInfo);
            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("https://api.storekit-sandbox.apple.com/inApps/v1/transactions/2000000101", request.Uri.AbsoluteUri);
            Assert.False(request.HasContent);
            Assert.Equal("application/json", request.Accept);
            Assert.Equal("Apple.Receipt.Verificator", request.UserAgent);
            AssertValidToken(request.Token, TestPki.Now);
        }

        [Fact]
        public async Task ProductionEnvironment_UsesTheProductionHost()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TransactionInfoJson("abc")));

            await Client(handler, AppleReceiptVerificationType.Production).GetTransactionInfoAsync("1");

            Assert.Equal("https://api.storekit.apple.com/inApps/v1/transactions/1", handler.Requests[0].Uri.AbsoluteUri);
        }

        [Fact]
        public async Task ApiBaseAddress_ReplacesTheHost()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TransactionInfoJson("abc")));

            await Client(handler, configure: o => o.ApiBaseAddress = new Uri("https://test.example/prefix")).GetTransactionInfoAsync("1");

            Assert.Equal("https://test.example/prefix/inApps/v1/transactions/1", handler.Requests[0].Uri.AbsoluteUri);
        }

        [Fact]
        public async Task TransactionId_IsEscapedAndValidated()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TransactionInfoJson("abc")));
            var client = Client(handler);

            await client.GetTransactionInfoAsync("a/b?c");

            Assert.Equal("/inApps/v1/transactions/a%2Fb%3Fc", handler.Requests[0].Uri.AbsolutePath + handler.Requests[0].Uri.Query);
            foreach (var invalid in new[] { "", ".", "..", null })
            {
                await Assert.ThrowsAsync<ArgumentException>(() => client.GetTransactionInfoAsync(invalid!));
            }
        }

        [Fact]
        public async Task GetTransactionHistory_SendsEveryQueryParameter()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json("{\"hasMore\":false,\"signedTransactions\":[]}"));
            var request = new TransactionHistoryRequest
            {
                StartDate = DateTimeOffset.FromUnixTimeMilliseconds(1777629600000),
                EndDate = DateTimeOffset.FromUnixTimeMilliseconds(1780308000000),
                ProductIds = { "com.example.app.a", "com.example.app.b" },
                ProductTypes = { TransactionHistoryProductType.AutoRenewable, TransactionHistoryProductType.NonRenewable, TransactionHistoryProductType.Consumable, TransactionHistoryProductType.NonConsumable },
                Sort = TransactionHistorySort.Descending,
                SubscriptionGroupIdentifiers = { "21000001", "21000002" },
                InAppOwnershipType = OwnershipType.FamilyShared,
                Revoked = false
            };

            await Client(handler).GetTransactionHistoryAsync("2000000100", request, "rev+1/2");

            Assert.Equal(
                "https://api.storekit-sandbox.apple.com/inApps/v2/history/2000000100?revision=rev%2B1%2F2&startDate=1777629600000&endDate=1780308000000"
                + "&productId=com.example.app.a&productId=com.example.app.b&productType=AUTO_RENEWABLE&productType=NON_RENEWABLE&productType=CONSUMABLE&productType=NON_CONSUMABLE"
                + "&sort=DESCENDING&subscriptionGroupIdentifier=21000001&subscriptionGroupIdentifier=21000002&inAppOwnershipType=FAMILY_SHARED&revoked=false",
                handler.Requests[0].Uri.AbsoluteUri);
        }

        [Fact]
        public async Task GetTransactionHistory_WithoutParameters_HasNoQuery()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json("{}"));

            await Client(handler).GetTransactionHistoryAsync("2000000100");

            Assert.Equal("https://api.storekit-sandbox.apple.com/inApps/v2/history/2000000100", handler.Requests[0].Uri.AbsoluteUri);
        }

        [Fact]
        public async Task GetAllSubscriptionStatuses_SendsRepeatedStatusFilter()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TestData.Read("status-response.json")));

            var response = await Client(handler).GetAllSubscriptionStatusesAsync("2000000100", new[] { SubscriptionStatus.Active, SubscriptionStatus.BillingGracePeriod, SubscriptionStatus.Revoked });

            Assert.Equal("https://api.storekit-sandbox.apple.com/inApps/v1/subscriptions/2000000100?status=1&status=4&status=5", handler.Requests[0].Uri.AbsoluteUri);
            Assert.Equal("21000001", response.Data![0].SubscriptionGroupIdentifier);
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Client(handler).GetAllSubscriptionStatusesAsync("1", new[] { (SubscriptionStatus)9 }));
        }

        [Fact]
        public async Task EveryRequest_GetsANewTokenWithTheCurrentTime()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TransactionInfoJson("abc")));
            var client = Client(handler);

            await client.GetTransactionInfoAsync("1");
            _time.Advance(TimeSpan.FromSeconds(30));
            await client.GetTransactionInfoAsync("1");

            Assert.NotEqual(handler.Requests[0].Token, handler.Requests[1].Token);
            AssertValidToken(handler.Requests[0].Token, TestPki.Now);
            AssertValidToken(handler.Requests[1].Token, TestPki.Now.AddSeconds(30));
        }

        private void AssertValidToken(string token, DateTimeOffset issuedAt)
        {
            var parts = token.Split('.');
            Assert.Equal(3, parts.Length);
            var header = JsonDocument.Parse(Jws.Decode(parts[0])).RootElement;
            var payload = JsonDocument.Parse(Jws.Decode(parts[1])).RootElement;
            Assert.Equal("ES256", header.GetProperty("alg").GetString());
            Assert.Equal(KeyId, header.GetProperty("kid").GetString());
            Assert.Equal("JWT", header.GetProperty("typ").GetString());
            Assert.Equal(IssuerId, payload.GetProperty("iss").GetString());
            Assert.Equal("appstoreconnect-v1", payload.GetProperty("aud").GetString());
            Assert.Equal(TestData.BundleId, payload.GetProperty("bid").GetString());
            Assert.Equal(issuedAt.ToUnixTimeSeconds(), payload.GetProperty("iat").GetInt64());
            Assert.Equal(issuedAt.AddMinutes(5).ToUnixTimeSeconds(), payload.GetProperty("exp").GetInt64());
            Assert.True(_apiKey.VerifyData(Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]), Jws.Decode(parts[2]), HashAlgorithmName.SHA256, DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
        }

        // Paging.

        private FakeHttpMessageHandler ThreePages() => new FakeHttpMessageHandler(request =>
        {
            var revision = HttpUtility.ParseQueryString(request.RequestUri!.Query)["revision"];
            var (ids, next) = revision switch
            {
                null => (new[] { "t1", "t2" }, "r2"),
                "r2" => (new[] { "t3", "t4" }, "r3"),
                "r3" => (new[] { "t5" }, (string?)null),
                _ => throw new InvalidOperationException(revision)
            };
            var page = new JsonObject
            {
                ["bundleId"] = TestData.BundleId,
                ["environment"] = "Sandbox",
                ["hasMore"] = next is not null,
                ["revision"] = next ?? "r-final",
                ["signedTransactions"] = new JsonArray(ids.Select(id => (JsonNode?)JsonValue.Create(SignedTransaction(id))).ToArray())
            };
            return FakeHttpMessageHandler.Json(page.ToJsonString());
        });

        [Fact]
        public async Task GetTransactions_FollowsRevisionAcrossPages_AndVerifiesEachTransaction()
        {
            var handler = ThreePages();
            var request = new TransactionHistoryRequest { Sort = TransactionHistorySort.Ascending, ProductTypes = { TransactionHistoryProductType.AutoRenewable } };
            var ids = new List<string?>();

            await foreach (var transaction in Client(handler).GetTransactionsAsync("2000000100", request))
            {
                ids.Add(transaction.TransactionId);
            }

            Assert.Equal(new[] { "t1", "t2", "t3", "t4", "t5" }, ids);
            Assert.Equal(new[] { "?productType=AUTO_RENEWABLE&sort=ASCENDING", "?revision=r2&productType=AUTO_RENEWABLE&sort=ASCENDING", "?revision=r3&productType=AUTO_RENEWABLE&sort=ASCENDING" },
                handler.Requests.Select(r => r.Uri.Query));
        }

        [Fact]
        public async Task GetTransactionHistoryPages_ReturnsRawPages()
        {
            var pages = new List<HistoryResponse>();

            await foreach (var page in Client(ThreePages()).GetTransactionHistoryPagesAsync("2000000100"))
            {
                pages.Add(page);
            }

            Assert.Equal(new[] { 2, 2, 1 }, pages.Select(p => p.SignedTransactions!.Count));
            Assert.False(pages[2].HasMore);
        }

        [Theory]
        [InlineData("{\"hasMore\":true}")]
        [InlineData("{\"hasMore\":true,\"revision\":\"\"}")]
        public async Task Paging_StopsWhenHasMoreHasNoRevision(string json)
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(json));

            await Assert.ThrowsAsync<AppStoreServerApiException>(async () =>
            {
                await foreach (var _ in Client(handler).GetTransactionHistoryPagesAsync("1"))
                {
                }
            });
            Assert.Single(handler.Requests);
        }

        [Fact]
        public async Task Paging_StopsWhenTheRevisionRepeats()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json("{\"hasMore\":true,\"revision\":\"same\"}"));

            await Assert.ThrowsAsync<AppStoreServerApiException>(async () =>
            {
                await foreach (var _ in Client(handler).GetTransactionHistoryPagesAsync("1"))
                {
                }
            });
            Assert.Equal(2, handler.Requests.Count);
        }

        [Fact]
        public async Task Paging_StopsWhenAnEarlierRevisionReturns()
        {
            var handler = new FakeHttpMessageHandler(request =>
            {
                var next = HttpUtility.ParseQueryString(request.RequestUri!.Query)["revision"] == "A" ? "B" : "A";
                return FakeHttpMessageHandler.Json($"{{\"hasMore\":true,\"revision\":\"{next}\"}}");
            });

            var exception = await Assert.ThrowsAsync<AppStoreServerApiException>(async () =>
            {
                await foreach (var _ in Client(handler).GetTransactionHistoryPagesAsync("1"))
                {
                }
            });

            Assert.Equal(HttpStatusCode.OK, exception.StatusCode);
            Assert.Equal(new[] { "", "?revision=A", "?revision=B" }, handler.Requests.Select(r => r.Uri.Query));
        }

        // Verified layer.

        [Fact]
        public async Task GetTransaction_ReturnsVerifiedTransaction()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TransactionInfoJson(SignedTransaction("2000000101"))));

            var transaction = await Client(handler).GetTransactionAsync("2000000101");

            Assert.Equal("2000000101", transaction.TransactionId);
            Assert.Equal(AppStoreEnvironment.Sandbox, transaction.Environment);
        }

        [Fact]
        public async Task GetTransaction_ForAnotherBundle_IsRejected()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TransactionInfoJson(SignedTransaction("1", bundleId: "com.example.other"))));

            var exception = await Assert.ThrowsAsync<VerificationException>(() => Client(handler).GetTransactionAsync("1"));

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, exception.Reason);
        }

        [Fact]
        public async Task GetTransaction_FromAnotherEnvironment_IsRejected()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TransactionInfoJson(SignedTransaction("1", environment: "Sandbox"))));

            var exception = await Assert.ThrowsAsync<VerificationException>(() => Client(handler, AppleReceiptVerificationType.Production).GetTransactionAsync("1"));

            Assert.Equal(VerificationFailure.InvalidEnvironment, exception.Reason);
        }

        [Fact]
        public async Task GetTransaction_WithoutSignedData_IsRejected()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json("{}"));

            Assert.Equal(VerificationFailure.InvalidFormat, (await Assert.ThrowsAsync<VerificationException>(() => Client(handler).GetTransactionAsync("1"))).Reason);
        }

        [Fact]
        public async Task GetTransaction_ByOriginalTransactionId_IsAccepted()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TransactionInfoJson(SignedTransaction("2000000101"))));

            var transaction = await Client(handler).GetTransactionAsync("2000000100");

            Assert.Equal("2000000101", transaction.TransactionId);
            Assert.Equal("2000000100", transaction.OriginalTransactionId);
        }

        [Fact]
        public async Task GetTransaction_ReturningAnotherTransaction_IsRejected()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TransactionInfoJson(SignedTransaction("2000000101"))));

            var exception = await Assert.ThrowsAsync<VerificationException>(() => Client(handler).GetTransactionAsync("2000000999"));

            Assert.Equal(VerificationFailure.InvalidPayload, exception.Reason);
        }

        [Fact]
        public async Task GetTransactions_WithOneTransactionForAnotherEnvironment_IsRejected()
        {
            var page = new JsonObject { ["hasMore"] = false, ["signedTransactions"] = new JsonArray(SignedTransaction("t1"), SignedTransaction("t2", environment: "Production")) };
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(page.ToJsonString()));
            var ids = new List<string?>();

            var exception = await Assert.ThrowsAsync<VerificationException>(async () =>
            {
                await foreach (var transaction in Client(handler).GetTransactionsAsync("1"))
                {
                    ids.Add(transaction.TransactionId);
                }
            });

            Assert.Equal(VerificationFailure.InvalidEnvironment, exception.Reason);
            Assert.Equal(new[] { "t1" }, ids);
        }

        private string StatusJson(string signedTransaction, string? signedRenewalInfo, string? originalTransactionId = "2000000100") => new JsonObject
        {
            ["environment"] = "Sandbox",
            ["bundleId"] = TestData.BundleId,
            ["data"] = new JsonArray(new JsonObject
            {
                ["subscriptionGroupIdentifier"] = "21000001",
                ["lastTransactions"] = new JsonArray(new JsonObject
                {
                    ["originalTransactionId"] = originalTransactionId,
                    ["status"] = 1,
                    ["signedTransactionInfo"] = signedTransaction,
                    ["signedRenewalInfo"] = signedRenewalInfo
                })
            })
        }.ToJsonString();

        [Fact]
        public async Task GetSubscriptionStatuses_ReturnsVerifiedTransactionAndRenewalInfo()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(StatusJson(SignedTransaction("2000000101"), SignedRenewalInfo())));

            var status = Assert.Single(await Client(handler).GetSubscriptionStatusesAsync("2000000100", new[] { SubscriptionStatus.Active }));

            Assert.Equal("21000001", status.SubscriptionGroupIdentifier);
            Assert.Equal("2000000100", status.OriginalTransactionId);
            Assert.Equal(SubscriptionStatus.Active, status.Status);
            Assert.Equal(1, status.RawStatus);
            Assert.Equal("2000000101", status.Transaction.TransactionId);
            Assert.Equal("com.example.app.pro.yearly", status.RenewalInfo!.AutoRenewProductId);
            Assert.EndsWith("?status=1", handler.Requests[0].Uri.AbsoluteUri);
        }

        [Fact]
        public async Task GetSubscriptionStatuses_WithoutRenewalInfo_HasNullRenewalInfo()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(StatusJson(SignedTransaction("2000000101"), null)));

            Assert.Null(Assert.Single(await Client(handler).GetSubscriptionStatusesAsync("2000000100")).RenewalInfo);
        }

        [Fact]
        public async Task GetSubscriptionStatuses_RenewalInfoOfAnotherSubscription_IsRejected()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(StatusJson(SignedTransaction("2000000101"), SignedRenewalInfo("2999999999"))));

            Assert.Equal(VerificationFailure.InvalidPayload, (await Assert.ThrowsAsync<VerificationException>(() => Client(handler).GetSubscriptionStatusesAsync("2000000100"))).Reason);
        }

        [Fact]
        public async Task GetSubscriptionStatuses_RenewalInfoFromAnotherEnvironment_IsRejected()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(StatusJson(SignedTransaction("2000000101"), SignedRenewalInfo(environment: "Production"))));

            Assert.Equal(VerificationFailure.InvalidEnvironment, (await Assert.ThrowsAsync<VerificationException>(() => Client(handler).GetSubscriptionStatusesAsync("2000000100"))).Reason);
        }

        [Fact]
        public async Task GetSubscriptionStatuses_ResponseOriginalTransactionIdOfAnotherSubscription_IsRejected()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(StatusJson(SignedTransaction("2000000101"), SignedRenewalInfo(), originalTransactionId: "2999999999")));

            Assert.Equal(VerificationFailure.InvalidPayload, (await Assert.ThrowsAsync<VerificationException>(() => Client(handler).GetSubscriptionStatusesAsync("2000000100"))).Reason);
        }

        [Fact]
        public async Task GetSubscriptionStatuses_WithoutResponseOriginalTransactionId_IsAccepted()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(StatusJson(SignedTransaction("2000000101"), SignedRenewalInfo(), originalTransactionId: null)));

            var status = Assert.Single(await Client(handler).GetSubscriptionStatusesAsync("2000000100"));

            Assert.Null(status.OriginalTransactionId);
            Assert.Equal("2000000100", status.Transaction.OriginalTransactionId);
        }

        // Errors.

        private async Task<AppStoreServerApiException> Fail(HttpResponseMessage response)
        {
            var handler = new FakeHttpMessageHandler(_ => response);
            var exception = await Assert.ThrowsAsync<AppStoreServerApiException>(() => Client(handler).GetTransactionInfoAsync("1"));
            Assert.DoesNotContain(handler.Requests[0].Token, exception.ToString());
            Assert.DoesNotContain("PRIVATE KEY", exception.ToString());
            return exception;
        }

        [Fact]
        public async Task BadRequest_WithKnownCode()
        {
            var exception = await Fail(FakeHttpMessageHandler.Json("{\"errorCode\":4000006,\"errorMessage\":\"Invalid transaction id.\"}", HttpStatusCode.BadRequest));

            Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
            Assert.Equal(4000006, exception.ErrorCode);
            Assert.Equal(ApiErrorCode.InvalidTransactionId, exception.ApiError);
            Assert.Equal("Invalid transaction id.", exception.ErrorMessage);
            Assert.Contains("4000006", exception.Message);
            Assert.Null(exception.RetryAfter);
        }

        [Fact]
        public async Task UnknownErrorCode_IsKeptRaw()
        {
            var exception = await Fail(FakeHttpMessageHandler.Json("{\"errorCode\":4009999,\"errorMessage\":\"Something new.\",\"extra\":1}", HttpStatusCode.BadRequest));

            Assert.Equal(4009999, exception.ErrorCode);
            Assert.Null(exception.ApiError);
            Assert.Equal("Something new.", exception.ErrorMessage);
        }

        [Theory]
        [InlineData(4000000)]
        [InlineData(4030008)]
        [InlineData(4010000)]
        public async Task CodeNotDocumentedForTheseEndpoints_IsKeptRaw(long code)
        {
            var exception = await Fail(FakeHttpMessageHandler.Json($"{{\"errorCode\":{code},\"errorMessage\":\"Other.\"}}", HttpStatusCode.BadRequest));

            Assert.Equal(code, exception.ErrorCode);
            Assert.Null(exception.ApiError);
        }

        [Fact]
        public void ApiErrorCode_ContainsExactlyTheCodesDocumentedForTheseEndpoints()
        {
            var expected = new long[]
            {
                4000002, 4000005, 4000006, 4000015, 4000016, 4000021, 4000022, 4000023, 4000024, 4000025, 4000026, 4000030, 4000031, 4000048,
                4040001, 4040002, 4040003, 4040004, 4040010, 4290000, 5000000, 5000001
            };

            Assert.Equal(expected, Enum.GetValues(typeof(ApiErrorCode)).Cast<ApiErrorCode>().Select(c => (long)c).OrderBy(c => c));
        }

        [Fact]
        public async Task Unauthorized_HasAClearMessage()
        {
            var exception = await Fail(new HttpResponseMessage(HttpStatusCode.Unauthorized));

            Assert.Equal(HttpStatusCode.Unauthorized, exception.StatusCode);
            Assert.Contains("IssuerId", exception.Message);
            Assert.Contains("KeyId", exception.Message);
            Assert.Contains("BundleId", exception.Message);
            Assert.Null(exception.ErrorCode);
            Assert.Null(exception.RawResponseBody);
        }

        [Fact]
        public async Task NotFound_WithCode()
        {
            var exception = await Fail(FakeHttpMessageHandler.Json("{\"errorCode\":4040010,\"errorMessage\":\"Transaction id not found.\"}", HttpStatusCode.NotFound));

            Assert.Equal(ApiErrorCode.TransactionIdNotFound, exception.ApiError);
        }

        [Fact]
        public async Task TooManyRequests_WithRetryAfterInMilliseconds()
        {
            var response = FakeHttpMessageHandler.Json("{\"errorCode\":4290000,\"errorMessage\":\"Rate limit exceeded.\"}", (HttpStatusCode)429);
            response.Headers.TryAddWithoutValidation("Retry-After", "1780308000000");

            var exception = await Fail(response);

            Assert.Equal(ApiErrorCode.RateLimitExceeded, exception.ApiError);
            Assert.Equal(DateTimeOffset.FromUnixTimeMilliseconds(1780308000000), exception.RetryAfter);
            Assert.Equal("1780308000000", exception.RawRetryAfter);
            Assert.Contains("rate limit", exception.Message);
        }

        [Fact]
        public async Task TooManyRequests_WithRetryAfterAsHttpDate()
        {
            var response = FakeHttpMessageHandler.Json("{\"errorCode\":4290000}", (HttpStatusCode)429);
            response.Headers.TryAddWithoutValidation("Retry-After", "Mon, 01 Jun 2026 10:00:00 GMT");

            var exception = await Fail(response);

            Assert.Equal(new DateTimeOffset(2026, 6, 1, 10, 0, 0, TimeSpan.Zero), exception.RetryAfter);
        }

        [Theory]
        [InlineData("")]
        [InlineData("soon")]
        [InlineData("-5")]
        [InlineData("1.5")]
        [InlineData("99999999999999999999")]
        [InlineData("9223372036854775807")]
        public void RetryAfter_InOtherFormats_IsNull(string raw)
        {
            Assert.Null(AppStoreServerClient.ParseRetryAfter(raw));
        }

        [Fact]
        public async Task ServerError_WithNonJsonBody()
        {
            var response = new HttpResponseMessage(HttpStatusCode.InternalServerError) { Content = new StringContent("<html>upstream error</html>", Encoding.UTF8, "text/html") };

            var exception = await Fail(response);

            Assert.Equal(HttpStatusCode.InternalServerError, exception.StatusCode);
            Assert.Null(exception.ErrorCode);
            Assert.Equal("<html>upstream error</html>", exception.RawResponseBody);
        }

        [Fact]
        public async Task ErrorBody_IsCappedInTheException()
        {
            var exception = await Fail(new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent(new string('x', 100_000)) });

            Assert.Equal(AppStoreServerApiException.MaxRawResponseBodyLength, exception.RawResponseBody!.Length);
        }

        [Fact]
        public async Task OversizedSuccessBody_IsRejected()
        {
            var body = "{\"signedTransactionInfo\":\"" + new string('a', 2000) + "\"}";
            var handler = new FakeHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new System.IO.MemoryStream(Encoding.UTF8.GetBytes(body))) });
            var client = Client(handler);
            client.MaxResponseBytes = 1024;

            var exception = await Assert.ThrowsAsync<AppStoreServerApiException>(() => client.GetTransactionInfoAsync("1"));

            Assert.Equal(HttpStatusCode.OK, exception.StatusCode);
            Assert.Contains("1024", exception.Message);
        }

        [Fact]
        public async Task OversizedContentLength_IsRejectedBeforeReading()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TransactionInfoJson(new string('a', 5000))));
            var client = Client(handler);
            client.MaxResponseBytes = 1024;

            await Assert.ThrowsAsync<AppStoreServerApiException>(() => client.GetTransactionInfoAsync("1"));
        }

        [Theory]
        [InlineData("{\"signedTransactionInfo\":")]
        [InlineData("not json")]
        [InlineData("null")]
        [InlineData("{\"signedTransactionInfo\":42}")]
        [InlineData("")]
        public async Task MalformedSuccessBody_IsRejected(string body)
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(body));

            var exception = await Assert.ThrowsAsync<AppStoreServerApiException>(() => Client(handler).GetTransactionInfoAsync("1"));

            Assert.Equal(HttpStatusCode.OK, exception.StatusCode);
            Assert.IsAssignableFrom<JsonException>(exception.InnerException);
        }

        [Fact]
        public async Task Cancellation_IsHonoured()
        {
            var handler = new FakeHttpMessageHandler(async (_, token) =>
            {
                await Task.Delay(Timeout.Infinite, token);
                return new HttpResponseMessage(HttpStatusCode.OK);
            });
            using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Client(handler).GetTransactionInfoAsync("1", cancellation.Token));
        }

        private static FakeHttpMessageHandler StalledBody() => new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new StreamContent(new StalledStream()) });

        [Fact]
        public async Task Timeout_CoversReadingTheBody()
        {
            var client = Client(StalledBody(), timeout: TimeSpan.FromMilliseconds(200));

            var exception = await Assert.ThrowsAsync<TaskCanceledException>(() => client.GetTransactionInfoAsync("1")).WaitAsync(TimeSpan.FromSeconds(30));

            Assert.IsType<TimeoutException>(exception.InnerException);
        }

        [Fact]
        public async Task CallerCancellationWhileReadingTheBody_IsNotATimeout()
        {
            var client = Client(StalledBody(), timeout: TimeSpan.FromMinutes(5));
            using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

            var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.GetTransactionInfoAsync("1", cancellation.Token)).WaitAsync(TimeSpan.FromSeconds(30));

            Assert.Equal(cancellation.Token, exception.CancellationToken);
            Assert.IsNotType<TimeoutException>(exception.InnerException);
        }

        [Fact]
        public async Task InfiniteTimeout_IsAllowed()
        {
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(TransactionInfoJson("abc")));

            var response = await Client(handler, timeout: Timeout.InfiniteTimeSpan).GetTransactionInfoAsync("1");

            Assert.Equal("abc", response.SignedTransactionInfo);
        }

        [Fact]
        public async Task Cancellation_StopsPaging()
        {
            using var cancellation = new CancellationTokenSource();
            var client = Client(ThreePages());

            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            {
                await foreach (var _ in client.GetTransactionsAsync("1", cancellationToken: cancellation.Token))
                {
                    cancellation.Cancel();
                }
            });
        }

        [Fact]
        public void InvalidBaseAddress_IsRejected()
        {
            var options = Options(AppleReceiptVerificationType.Sandbox);
            options.ApiBaseAddress = new Uri("/relative", UriKind.Relative);
            using var verifier = VerifierFactory.Create(_chain.Root.Der);
            using var tokens = new BearerTokenGenerator(Options(AppleReceiptVerificationType.Sandbox));
            using var http = new HttpClient();

            Assert.Throws<ArgumentException>(() => new AppStoreServerClient(http, verifier, tokens, options));
            Assert.Contains(options.GetApiClientErrors(), e => e.Contains("ApiBaseAddress"));
        }

        [Theory]
        [InlineData("http://api.storekit.apple.com/")]
        [InlineData("ftp://test.example/")]
        public void NonHttpsBaseAddress_IsRejected(string address)
        {
            var options = Options(AppleReceiptVerificationType.Sandbox);
            options.ApiBaseAddress = new Uri(address);
            using var verifier = VerifierFactory.Create(_chain.Root.Der);
            using var tokens = new BearerTokenGenerator(Options(AppleReceiptVerificationType.Sandbox));
            using var http = new HttpClient();

            Assert.Contains("absolute https address", Assert.Throws<ArgumentException>(() => new AppStoreServerClient(http, verifier, tokens, options)).Message);
            Assert.Contains(options.GetApiClientErrors(), e => e == "ApiBaseAddress must be an absolute https address.");
        }

        /// <summary>A response body that never delivers data until the read is canceled.</summary>
        private sealed class StalledStream : System.IO.Stream
        {
            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();
            public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
            {
                await Task.Delay(Timeout.Infinite, cancellationToken);
                return 0;
            }

            public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
                ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

            public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
            public override void Flush() { }
            public override long Seek(long offset, System.IO.SeekOrigin origin) => throw new NotSupportedException();
            public override void SetLength(long value) => throw new NotSupportedException();
            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        }
    }
}
