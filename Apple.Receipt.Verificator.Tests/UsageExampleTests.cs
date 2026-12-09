#nullable enable

using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Apple.Receipt.Models.AppStoreServer;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Modules;
using Apple.Receipt.Verificator.Services;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    public class UsageExampleTests : IDisposable
    {
        private readonly TestChain _chain = TestChain.Create();
        private readonly ECDsa _apiKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        public void Dispose()
        {
            _apiKey.Dispose();
            _chain.Dispose();
        }

        private static void Register(IServiceCollection services, string issuerId, string keyId, string privateKeyPem)
        {
            services.RegisterAppleReceiptVerificator(options =>
            {
                options.BundleId = "com.example.app";
                options.VerificationType = AppleReceiptVerificationType.Sandbox;
                options.AppAppleId = 6400000001; // required for Production
                options.IssuerId = issuerId;
                options.KeyId = keyId;
                options.PrivateKey = privateKeyPem; // load from a secret store
            });
        }

        private static async Task<string> Use(IServiceProvider provider, string signedTransactionFromApp, string signedPayloadFromNotification)
        {
            var verificator = provider.GetRequiredService<IAppStoreVerificatorService>();

            // 1. A signed transaction sent by the app (StoreKit 2 Transaction.jwsRepresentation).
            JWSTransactionDecodedPayload purchase = verificator.VerifyTransaction(signedTransactionFromApp);

            // 2. Look the transaction up on Apple's server; the result is verified as well.
            JWSTransactionDecodedPayload current = await verificator.GetTransactionAsync(purchase.TransactionId!);

            // 3. An App Store Server Notification V2: verify it, then verify the nested signed data.
            ResponseBodyV2DecodedPayload notification = verificator.VerifyNotification(signedPayloadFromNotification);
            if (notification.NotificationType == NotificationType.Refund && notification.Data is NotificationData data)
            {
                JWSTransactionDecodedPayload? refunded = verificator.VerifyTransaction(data);
                return $"{current.ProductId} refunded at {refunded?.RevocationDate:O}";
            }

            return $"{current.ProductId} {notification.RawNotificationType}";
        }

        [Fact]
        public async Task Example_RunsEndToEnd()
        {
            var signedTransaction = _chain.Sign(TestData.Read("transaction.json"));
            var services = new ServiceCollection();
            Register(services, "0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0", "TESTKEY001", _apiKey.ExportPkcs8PrivateKeyPem());
            services.Configure<AppleReceiptVerificationSettings>(options =>
            {
                options.EnableOnlineChecks = false;
                options.TrustedRootCertificates = new List<byte[]> { _chain.Root.Der };
            });
            var handler = new FakeHttpMessageHandler(_ => FakeHttpMessageHandler.Json(new JsonObject { ["signedTransactionInfo"] = signedTransaction }.ToJsonString()));
            services.AddHttpClient(AppleReceiptVerificatorExtension.AppStoreServerHttpClientName).ConfigurePrimaryHttpMessageHandler(() => handler);
            using var provider = services.BuildServiceProvider();
            var notification = TestData.Edit(TestData.Read("notification-data.json"), root =>
            {
                root["notificationType"] = "REFUND";
                root["data"]!["signedTransactionInfo"] = signedTransaction;
            });

            var result = await Use(provider, signedTransaction, _chain.Sign(notification));

            Assert.Equal("com.example.app.pro.monthly refunded at 2026-05-20T08:30:00.0000000+00:00", result);
            Assert.Equal("https://api.storekit-sandbox.apple.com/inApps/v1/transactions/2000000101", handler.Requests[0].Uri.AbsoluteUri);
        }
    }
}
