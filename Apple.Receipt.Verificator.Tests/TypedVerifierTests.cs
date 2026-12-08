#nullable enable

using System;
using System.Text.Json.Nodes;
using Apple.Receipt.Models.AppStoreServer;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Models.AppStoreServer;
using Apple.Receipt.Verificator.Services.Internal;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    public class TypedVerifierTests : IDisposable
    {
        private readonly TestChain _chain = TestChain.Create();

        public void Dispose() => _chain.Dispose();

        private SignedDataVerifier Sandbox(string bundleId = TestData.BundleId) =>
            VerifierFactory.Create(_chain.Root.Der, AppleReceiptVerificationType.Sandbox, bundleId: bundleId);

        private SignedDataVerifier Production(long appAppleId = TestData.AppAppleId) =>
            VerifierFactory.Create(_chain.Root.Der, AppleReceiptVerificationType.Production, appAppleId);

        private string Sign(string json) => _chain.Sign(json);

        private static VerificationFailure Reject(Action action) => Assert.Throws<VerificationException>(action).Reason;

        // Transactions: bundle ID and environment.

        [Fact]
        public void Transaction_IsAccepted()
        {
            using var verifier = Sandbox();

            var transaction = verifier.VerifyAndDecodeTransaction(Sign(TestData.Read("transaction.json")));

            Assert.Equal("2000000101", transaction.TransactionId);
            Assert.Equal(AppStoreEnvironment.Sandbox, transaction.Environment);
        }

        [Fact]
        public void Transaction_WrongBundle_IsInvalidAppIdentifier()
        {
            using var verifier = Sandbox("com.example.other");

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => verifier.VerifyAndDecodeTransaction(Sign(TestData.Read("transaction.json")))));
        }

        [Fact]
        public void Transaction_WrongEnvironment_IsInvalidEnvironment()
        {
            using var verifier = Production();

            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => verifier.VerifyAndDecodeTransaction(Sign(TestData.Read("transaction.json")))));
        }

        [Theory]
        [InlineData("Xcode")]
        [InlineData("LocalTesting")]
        [InlineData("sandbox")]
        public void Transaction_UnsupportedEnvironment_IsInvalidEnvironment(string environment)
        {
            using var verifier = Sandbox();

            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => verifier.VerifyAndDecodeTransaction(Sign(TestData.Edit("transaction.json", "", "environment", environment)))));
        }

        [Fact]
        public void Transaction_InProduction_DoesNotCheckAppAppleId()
        {
            // Transactions carry no appAppleId; like Apple's library, only bundle ID and environment are compared.
            using var verifier = Production(1);

            var transaction = verifier.VerifyAndDecodeTransaction(Sign(TestData.Edit("transaction.json", "", "environment", "Production")));

            Assert.Equal(AppStoreEnvironment.Production, transaction.Environment);
        }

        [Fact]
        public void Transaction_WithWrongJsonType_IsInvalidPayload()
        {
            using var verifier = Sandbox();

            Assert.Equal(VerificationFailure.InvalidPayload, Reject(() => verifier.VerifyAndDecodeTransaction(Sign(TestData.Edit("transaction.json", "", "price", "10990")))));
        }

        // Renewal information: environment only.

        [Fact]
        public void RenewalInfo_IsAccepted()
        {
            using var verifier = Sandbox();

            var renewalInfo = verifier.VerifyAndDecodeRenewalInfo(Sign(TestData.Read("renewal-info.json")));

            Assert.Equal("2000000100", renewalInfo.OriginalTransactionId);
        }

        [Fact]
        public void RenewalInfo_IsNotCheckedForBundle()
        {
            using var verifier = Sandbox("com.example.other");

            Assert.Equal("2000000100", verifier.VerifyAndDecodeRenewalInfo(Sign(TestData.Read("renewal-info.json"))).OriginalTransactionId);
        }

        [Fact]
        public void RenewalInfo_WrongEnvironment_IsInvalidEnvironment()
        {
            using var verifier = Production();

            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => verifier.VerifyAndDecodeRenewalInfo(Sign(TestData.Read("renewal-info.json")))));
        }

        // App transactions: bundle ID, appAppleId in production, receiptType.

        [Fact]
        public void AppTransaction_IsAccepted()
        {
            using var verifier = Sandbox();

            var appTransaction = verifier.VerifyAndDecodeAppTransaction(Sign(TestData.Read("app-transaction.json")));

            Assert.Equal(AppStoreEnvironment.Sandbox, appTransaction.ReceiptType);
        }

        [Fact]
        public void AppTransaction_WrongBundle_IsInvalidAppIdentifier()
        {
            using var verifier = Sandbox("com.example.other");

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => verifier.VerifyAndDecodeAppTransaction(Sign(TestData.Read("app-transaction.json")))));
        }

        [Fact]
        public void AppTransaction_WrongReceiptType_IsInvalidEnvironment()
        {
            using var verifier = Production();

            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => verifier.VerifyAndDecodeAppTransaction(Sign(TestData.Read("app-transaction.json")))));
        }

        [Fact]
        public void AppTransaction_InProduction_RequiresMatchingAppAppleId()
        {
            var production = TestData.Edit("app-transaction.json", "", "receiptType", "Production");
            using var verifier = Production();
            using var otherApp = Production(TestData.AppAppleId + 1);

            Assert.Equal(TestData.AppAppleId, verifier.VerifyAndDecodeAppTransaction(Sign(production)).AppAppleId);
            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => otherApp.VerifyAndDecodeAppTransaction(Sign(production))));
            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => verifier.VerifyAndDecodeAppTransaction(Sign(TestData.Edit(production, root => root.Remove("appAppleId"))))));
        }

        [Fact]
        public void AppTransaction_InSandbox_IgnoresAppAppleId()
        {
            using var verifier = Sandbox();

            verifier.VerifyAndDecodeAppTransaction(Sign(TestData.Edit("app-transaction.json", "", "appAppleId", 1)));
        }

        // Notifications: where the app identifiers and environment come from.

        public static TheoryData<string, string> NotificationShapes => new TheoryData<string, string>
        {
            { "notification-data.json", "data" },
            { "notification-summary.json", "summary" },
            { "notification-external-purchase-token.json", "externalPurchaseToken" },
            { "notification-app-data.json", "appData" },
            { "notification-unclaim-info.json", "unclaimInfo" }
        };

        [Theory]
        [MemberData(nameof(NotificationShapes))]
        public void Notification_EachShape_IsAccepted(string file, string container)
        {
            using var verifier = Sandbox();

            var notification = verifier.VerifyAndDecodeNotification(Sign(TestData.Read(file)));

            Assert.NotNull(container switch
            {
                "data" => (object?)notification.Data,
                "summary" => notification.Summary,
                "externalPurchaseToken" => notification.ExternalPurchaseToken,
                "appData" => notification.AppData,
                _ => notification.UnclaimInfo
            });
        }

        [Theory]
        [MemberData(nameof(NotificationShapes))]
        public void Notification_EachShape_WrongBundle_IsInvalidAppIdentifier(string file, string container)
        {
            using var verifier = Sandbox();

            var json = TestData.Edit(file, container, "bundleId", "com.example.other");

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => verifier.VerifyAndDecodeNotification(Sign(json))));
        }

        [Theory]
        [MemberData(nameof(NotificationShapes))]
        public void Notification_EachShape_SandboxDataInProduction_IsInvalidEnvironment(string file, string container)
        {
            using var verifier = Production();

            var json = TestData.Edit(file, container, "appAppleId", TestData.AppAppleId);

            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => verifier.VerifyAndDecodeNotification(Sign(json))));
        }

        [Theory]
        [InlineData("notification-data.json", "data")]
        [InlineData("notification-summary.json", "summary")]
        [InlineData("notification-app-data.json", "appData")]
        [InlineData("notification-unclaim-info.json", "unclaimInfo")]
        public void Notification_InProduction_RequiresMatchingAppAppleId(string file, string container)
        {
            var production = TestData.Edit(file, container, "environment", "Production");
            using var verifier = Production();

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => verifier.VerifyAndDecodeNotification(Sign(production))));
            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => verifier.VerifyAndDecodeNotification(Sign(TestData.Edit(production, root => root[container]!["appAppleId"] = TestData.AppAppleId + 1)))));
            verifier.VerifyAndDecodeNotification(Sign(TestData.Edit(production, root => root[container]!["appAppleId"] = TestData.AppAppleId)));
        }

        [Fact]
        public void ExternalPurchaseToken_EnvironmentComesFromTheTokenIdPrefix()
        {
            var sandboxToken = TestData.Read("notification-external-purchase-token.json");
            var productionToken = TestData.Edit("notification-external-purchase-token.json", "externalPurchaseToken", "externalPurchaseId", "6c1f0a9e-2b3c-4d5e-8f70-1a2b3c4d5e6f");
            var tokenWithoutId = TestData.Edit(sandboxToken, root => root["externalPurchaseToken"]!.AsObject().Remove("externalPurchaseId"));
            using var sandbox = Sandbox();
            using var production = Production();

            sandbox.VerifyAndDecodeNotification(Sign(sandboxToken));
            production.VerifyAndDecodeNotification(Sign(productionToken));
            production.VerifyAndDecodeNotification(Sign(tokenWithoutId));
            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => sandbox.VerifyAndDecodeNotification(Sign(productionToken))));
            Assert.Equal(VerificationFailure.InvalidEnvironment, Reject(() => production.VerifyAndDecodeNotification(Sign(sandboxToken))));
        }

        [Fact]
        public void ExternalPurchaseToken_InProduction_RequiresMatchingAppAppleId()
        {
            var productionToken = TestData.Edit("notification-external-purchase-token.json", "externalPurchaseToken", "externalPurchaseId", "6c1f0a9e-2b3c-4d5e-8f70-1a2b3c4d5e6f");
            using var otherApp = Production(TestData.AppAppleId + 1);

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => otherApp.VerifyAndDecodeNotification(Sign(productionToken))));
        }

        [Theory]
        [InlineData("{\"notificationType\":\"TEST\",\"version\":\"2.0\",\"signedDate\":1777723200000}")]
        [InlineData("{\"notificationType\":\"TEST\",\"data\":null,\"summary\":null,\"signedDate\":1777723200000}")]
        [InlineData("{\"notificationType\":\"FUTURE\",\"futureObject\":{\"bundleId\":\"com.example.app\",\"environment\":\"Sandbox\"},\"signedDate\":1777723200000}")]
        public void Notification_WithoutKnownObject_IsRejected(string json)
        {
            using var verifier = Sandbox();

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => verifier.VerifyAndDecodeNotification(Sign(json))));
        }

        [Fact]
        public void Notification_DataTakesPrecedenceOverOtherObjects()
        {
            using var verifier = Sandbox();
            var json = TestData.Edit(TestData.Read("notification-data.json"), root => root["summary"] = new JsonObject { ["bundleId"] = "com.example.other", ["environment"] = "Production" });

            Assert.NotNull(verifier.VerifyAndDecodeNotification(Sign(json)).Summary);
        }

        // Nested signed data.

        private string NotificationWithNested(string signedTransaction, string? signedRenewalInfo) =>
            TestData.Edit(TestData.Read("notification-data.json"), root =>
            {
                root["data"]!["signedTransactionInfo"] = signedTransaction;
                root["data"]!["signedRenewalInfo"] = signedRenewalInfo;
            });

        [Fact]
        public void NestedSignedData_IsVerifiedAndDecoded()
        {
            using var verifier = Sandbox();
            var notification = verifier.VerifyAndDecodeNotification(Sign(NotificationWithNested(Sign(TestData.Read("transaction.json")), Sign(TestData.Read("renewal-info.json")))));

            Assert.Equal("2000000101", verifier.VerifyAndDecodeTransaction(notification.Data!)!.TransactionId);
            Assert.Equal("2000000100", verifier.VerifyAndDecodeRenewalInfo(notification.Data!)!.OriginalTransactionId);
        }

        [Fact]
        public void NestedSignedData_Tampered_IsRejected()
        {
            using var verifier = Sandbox();
            var signed = Sign(TestData.Read("transaction.json"));
            var parts = signed.Split('.');
            var tampered = parts[0] + "." + Jws.Encode(TestData.Edit(TestData.Read("transaction.json"), root => root["productId"] = "com.example.app.free")) + "." + parts[2];
            var notification = verifier.VerifyAndDecodeNotification(Sign(NotificationWithNested(tampered, null)));

            Assert.Equal(VerificationFailure.InvalidSignature, Reject(() => verifier.VerifyAndDecodeTransaction(notification.Data!)));
            Assert.Null(verifier.VerifyAndDecodeRenewalInfo(notification.Data!));
        }

        [Fact]
        public void NestedSignedData_ForAnotherApp_IsRejected()
        {
            using var verifier = Sandbox();
            var otherApp = Sign(TestData.Edit("transaction.json", "", "bundleId", "com.example.other"));
            var notification = verifier.VerifyAndDecodeNotification(Sign(NotificationWithNested(otherApp, null)));

            Assert.Equal(VerificationFailure.InvalidAppIdentifier, Reject(() => verifier.VerifyAndDecodeTransaction(notification.Data!)));
        }

        [Fact]
        public void NestedAppTransaction_IsVerifiedAndDecoded()
        {
            using var verifier = Sandbox();
            var json = TestData.Edit("notification-app-data.json", "appData", "signedAppTransactionInfo", Sign(TestData.Read("app-transaction.json")));

            var notification = verifier.VerifyAndDecodeNotification(Sign(json));

            Assert.Equal("704000000000000101", verifier.VerifyAndDecodeAppTransaction(notification.AppData!)!.AppTransactionId);
            Assert.Throws<ArgumentNullException>(() => verifier.VerifyAndDecodeAppTransaction((NotificationAppData)null!));
        }
    }
}
