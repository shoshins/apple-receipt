#nullable enable

using System.Linq;
using Apple.Receipt.Verificator.Modules;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    public class PublicApiTests
    {
        [Fact]
        public void VerificatorAssembly_ExportsOnlyTheIntendedTypes()
        {
            var expected = new[]
            {
                "Apple.Receipt.Verificator.Models.AppStoreServer.ApiErrorCode",
                "Apple.Receipt.Verificator.Models.AppStoreServer.AppStoreServerApiException",
                "Apple.Receipt.Verificator.Models.AppStoreServer.TransactionHistoryProductType",
                "Apple.Receipt.Verificator.Models.AppStoreServer.TransactionHistoryRequest",
                "Apple.Receipt.Verificator.Models.AppStoreServer.TransactionHistorySort",
                "Apple.Receipt.Verificator.Models.AppStoreServer.VerificationException",
                "Apple.Receipt.Verificator.Models.AppStoreServer.VerificationFailure",
                "Apple.Receipt.Verificator.Models.AppStoreServer.VerifiedSubscriptionStatus",
                "Apple.Receipt.Verificator.Models.AppleReceiptVerificationResult",
                "Apple.Receipt.Verificator.Models.AppleReceiptVerificationSettings",
                "Apple.Receipt.Verificator.Models.AppleReceiptVerificationType",
                "Apple.Receipt.Verificator.Models.IAPVerification.IAPVerificationResponse",
                "Apple.Receipt.Verificator.Models.IAPVerification.IAPVerificationResponseStatus",
                "Apple.Receipt.Verificator.Modules.AppleReceiptVerificatorExtension",
                "Apple.Receipt.Verificator.Services.IAppStoreVerificatorService",
                "Apple.Receipt.Verificator.Services.IAppleReceiptCustomVerificatorService",
                "Apple.Receipt.Verificator.Services.IAppleReceiptVerificatorService"
            };

            var exported = typeof(AppleReceiptVerificatorExtension).Assembly.GetExportedTypes()
                .Select(type => type.FullName)
                .OrderBy(name => name, System.StringComparer.Ordinal)
                .ToArray();

            Assert.Equal(expected.OrderBy(name => name, System.StringComparer.Ordinal), exported);
        }
    }
}
