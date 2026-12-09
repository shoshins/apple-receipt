using Apple.Receipt.Models;
using Apple.Receipt.Verificator.Models;

namespace Apple.Receipt.Verificator.Services
{
    /// <summary>
    /// Optional custom check of a parsed receipt before it is sent to Apple.
    /// Used with verifyReceipt, which Apple has deprecated. See <see cref="Apple.Receipt.Verificator.Services.IAppStoreVerificatorService"/>.
    /// </summary>
    public interface IAppleReceiptCustomVerificatorService
    {
        AppleReceiptVerificationResult? ValidateReceipt(AppleAppReceipt? receipt);
    }
}
