#nullable enable

using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Apple.Receipt.Models.AppStoreServer;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Models.AppStoreServer;
using Apple.Receipt.Verificator.Modules;
using Apple.Receipt.Verificator.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    public class AppStoreVerificatorServiceTests : IDisposable
    {
        private const string OtherBundleId = "com.example.other";

        private readonly TestChain _chain = TestChain.Create();
        private readonly ECDsa _apiKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        private readonly List<ServiceProvider> _providers = new List<ServiceProvider>();

        public void Dispose()
        {
            foreach (var provider in _providers)
            {
                provider.Dispose();
            }

            _apiKey.Dispose();
            _chain.Dispose();
        }

        private IAppStoreVerificatorService Service(FakeHttpMessageHandler? handler = null, bool withApiCredentials = true)
        {
            var services = new ServiceCollection();
            services.RegisterAppleReceiptVerificator(options =>
            {
                options.BundleId = TestData.BundleId;
                options.VerificationType = AppleReceiptVerificationType.Sandbox;
                options.EnableOnlineChecks = false;
                options.TrustedRootCertificates = new List<byte[]> { _chain.Root.Der };
                if (withApiCredentials)
                {
                    options.IssuerId = "0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0";
                    options.KeyId = "TESTKEY001";
                    options.PrivateKey = _apiKey.ExportPkcs8PrivateKeyPem();
                }
            });
            if (handler is not null)
            {
                services.AddHttpClient(AppleReceiptVerificatorExtension.AppStoreServerHttpClientName).ConfigurePrimaryHttpMessageHandler(() => handler);
            }

            var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
            _providers.Add(provider);
            return provider.GetRequiredService<IAppStoreVerificatorService>();
        }

        private string SignedTransaction(string transactionId = "2000000101", string bundleId = TestData.BundleId) =>
            _chain.Sign(TestData.Edit(TestData.Read("transaction.json"), root =>
            {
                root["transactionId"] = transactionId;
                root["bundleId"] = bundleId;
            }));

        private string SignedRenewalInfo(string environment = "Sandbox") =>
            _chain.Sign(TestData.Edit(TestData.Read("renewal-info.json"), root => root["environment"] = environment));

        private string SignedAppTransaction(string bundleId = TestData.BundleId) =>
            _chain.Sign(TestData.Edit(TestData.Read("app-transaction.json"), root => root["bundleId"] = bundleId));

        private string SignedNotification(string environment = "Sandbox") =>
            _chain.Sign(TestData.Edit(TestData.Read("notification-data.json"), root => root["data"]!["environment"] = environment));

        private static NotificationData Data(string? signedTransaction = null, string? signedRenewalInfo = null) =>
            new NotificationData { SignedTransactionInfo = signedTransaction, SignedRenewalInfo = signedRenewalInfo };

        private static VerificationFailure Reject(Action action) => Assert.Throws<VerificationException>(action).Reason;

        private static async Task<VerificationFailure> RejectAsync(Func<Task> action) => (await Assert.ThrowsAsync<VerificationException>(action)).Reason;

        private static FakeHttpMessageHandler Respond(JsonObject body) => new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(body.ToJsonString()));

        // Verify*.

        [Fact]
        public void VerifyTransaction_AcceptsOwnTransaction_RejectsAnotherApp()
        {
            var service = Service();

            Assert.Equal("2000000101", service.VerifyTransaction(SignedTransaction()).TransactionId);
            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => service.VerifyTransaction(SignedTransaction(bundleId: OtherBundleId))));
        }

        [Fact]
        public void VerifyRenewalInfo_AcceptsSandbox_RejectsProduction()
        {
            var service = Service();

            Assert.NotNull(service.VerifyRenewalInfo(SignedRenewalInfo()).OriginalTransactionId);
            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => service.VerifyRenewalInfo(SignedRenewalInfo("Production"))));
        }

        [Fact]
        public void VerifyAppTransaction_AcceptsOwnApp_RejectsAnotherApp()
        {
            var service = Service();

            Assert.Equal(TestData.BundleId, service.VerifyAppTransaction(SignedAppTransaction()).BundleId);
            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => service.VerifyAppTransaction(SignedAppTransaction(OtherBundleId))));
        }

        [Fact]
        public void VerifyNotification_AcceptsSandbox_RejectsProduction()
        {
            var service = Service();

            Assert.Equal(AppStoreEnvironment.Sandbox, service.VerifyNotification(SignedNotification()).Data!.Environment);
            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => service.VerifyNotification(SignedNotification("Production"))));
        }

        [Fact]
        public void VerifyTransaction_OfNotificationData_VerifiesNestedTransaction()
        {
            var service = Service();

            Assert.Equal("2000000101", service.VerifyTransaction(Data(SignedTransaction()))!.TransactionId);
            Assert.Null(service.VerifyTransaction(Data()));
            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => service.VerifyTransaction(Data(SignedTransaction(bundleId: OtherBundleId)))));
        }

        [Fact]
        public void VerifyRenewalInfo_OfNotificationData_VerifiesNestedRenewalInfo()
        {
            var service = Service();

            Assert.NotNull(service.VerifyRenewalInfo(Data(signedRenewalInfo: SignedRenewalInfo())));
            Assert.Null(service.VerifyRenewalInfo(Data()));
            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => service.VerifyRenewalInfo(Data(signedRenewalInfo: SignedRenewalInfo("Production")))));
        }

        [Fact]
        public void VerifyAppTransaction_OfNotificationAppData_VerifiesNestedAppTransaction()
        {
            var service = Service();

            Assert.NotNull(service.VerifyAppTransaction(new NotificationAppData { SignedAppTransactionInfo = SignedAppTransaction() }));
            Assert.Null(service.VerifyAppTransaction(new NotificationAppData()));
            Assert.Equal(VerificationFailure.InvalidAppIdentifier,
                Reject(() => service.VerifyAppTransaction(new NotificationAppData { SignedAppTransactionInfo = SignedAppTransaction(OtherBundleId) })));
        }

        // Get*.

        [Fact]
        public async Task GetTransaction_ReturnsVerifiedTransaction_RejectsAnotherApp()
        {
            var accepted = Service(Respond(new JsonObject { ["signedTransactionInfo"] = SignedTransaction() }));
            var rejected = Service(Respond(new JsonObject { ["signedTransactionInfo"] = SignedTransaction(bundleId: OtherBundleId) }));

            Assert.Equal("2000000101", (await accepted.GetTransactionAsync("2000000101")).TransactionId);
            Assert.Equal(VerificationFailure.InvalidAppIdentifier, await RejectAsync(() => rejected.GetTransactionAsync("2000000101")));
        }

        private JsonObject HistoryPage(string bundleId) => new JsonObject
        {
            ["bundleId"] = TestData.BundleId,
            ["environment"] = "Sandbox",
            ["hasMore"] = false,
            ["revision"] = "r1",
            ["signedTransactions"] = new JsonArray(JsonValue.Create(SignedTransaction("t1", bundleId)), JsonValue.Create(SignedTransaction("t2", bundleId)))
        };

        [Fact]
        public async Task GetTransactionHistory_ReturnsVerifiedTransactions_RejectsAnotherApp()
        {
            var accepted = Service(Respond(HistoryPage(TestData.BundleId)));
            var rejected = Service(Respond(HistoryPage(OtherBundleId)));
            var ids = new List<string?>();

            await foreach (var transaction in accepted.GetTransactionHistoryAsync("2000000100"))
            {
                ids.Add(transaction.TransactionId);
            }

            Assert.Equal(new[] { "t1", "t2" }, ids);
            Assert.Equal(VerificationFailure.InvalidAppIdentifier, await RejectAsync(async () =>
            {
                await foreach (var _ in rejected.GetTransactionHistoryAsync("2000000100"))
                {
                }
            }));
        }

        private JsonObject Statuses(string bundleId) => new JsonObject
        {
            ["environment"] = "Sandbox",
            ["bundleId"] = TestData.BundleId,
            ["data"] = new JsonArray(new JsonObject
            {
                ["subscriptionGroupIdentifier"] = "21000001",
                ["lastTransactions"] = new JsonArray(new JsonObject
                {
                    ["originalTransactionId"] = "2000000100",
                    ["status"] = 1,
                    ["signedTransactionInfo"] = SignedTransaction(bundleId: bundleId),
                    ["signedRenewalInfo"] = SignedRenewalInfo()
                })
            })
        };

        [Fact]
        public async Task GetSubscriptionStatuses_ReturnsVerifiedStatuses_RejectsAnotherApp()
        {
            var accepted = Service(Respond(Statuses(TestData.BundleId)));
            var rejected = Service(Respond(Statuses(OtherBundleId)));

            var status = Assert.Single(await accepted.GetSubscriptionStatusesAsync("2000000100", new[] { SubscriptionStatus.Active }));
            Assert.Equal(SubscriptionStatus.Active, status.Status);
            Assert.Equal("2000000101", status.Transaction.TransactionId);
            Assert.NotNull(status.RenewalInfo);
            Assert.Equal(VerificationFailure.InvalidAppIdentifier, await RejectAsync(() => rejected.GetSubscriptionStatusesAsync("2000000100")));
        }

        // Configuration.

        [Fact]
        public async Task VerifyOnlyConfiguration_Verifies_AndGetThrowsClearMessage()
        {
            var handler = Respond(new JsonObject { ["signedTransactionInfo"] = SignedTransaction() });
            var service = Service(handler, withApiCredentials: false);

            Assert.Equal("2000000101", service.VerifyTransaction(SignedTransaction()).TransactionId);
            var error = await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetTransactionAsync("2000000101"));
            Assert.Contains("IssuerId is required", error.Message);
            Assert.Contains("RegisterAppleReceiptVerificator", error.Message);
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetSubscriptionStatusesAsync("2000000100"));
            await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            {
                await foreach (var _ in service.GetTransactionHistoryAsync("2000000100"))
                {
                }
            });
            Assert.Empty(handler.Requests);
        }

        [Fact]
        public void Registration_ResolvesTheServiceAsSingleton()
        {
            var services = new ServiceCollection().RegisterAppleReceiptVerificator();
            using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

            var descriptor = Assert.Single(services, d => d.ServiceType == typeof(IAppStoreVerificatorService));
            Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
            Assert.Same(provider.GetRequiredService<IAppStoreVerificatorService>(), provider.GetRequiredService<IAppStoreVerificatorService>());
        }
    }
}
