using System;
using System.Reflection;
using Apple.Receipt.Verificator.Modules;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    public class ObsoleteEntryPointsTest
    {
        private const string Message = "Apple's verifyReceipt API is deprecated. Use IAppStoreVerificatorService instead.";

        [Fact]
        public void VerificatorService_IsObsolete()
        {
            var attribute = typeof(AppleReceiptVerificatorExtension).Assembly
                .GetType("Apple.Receipt.Verificator.Services.IAppleReceiptVerificatorService", true)!
                .GetCustomAttribute<ObsoleteAttribute>();

            Assert.NotNull(attribute);
            Assert.Equal(Message, attribute!.Message);
            Assert.False(attribute.IsError);
        }

        [Fact]
        public void RegistrationExtension_IsNotObsolete()
        {
            var attribute = typeof(AppleReceiptVerificatorExtension)
                .GetMethod("RegisterAppleReceiptVerificator")!
                .GetCustomAttribute<ObsoleteAttribute>();

            Assert.Null(attribute);
        }
    }
}
