using Apple.Receipt.Verificator.Models;
using System;
using System.Threading.Tasks;

namespace Apple.Receipt.Verificator.Services
{
    /// <summary>
    /// Verifies receipts through Apple's verifyReceipt endpoint, which Apple has deprecated.
    /// See <see cref="IAppStoreVerificatorService"/>.
    /// </summary>
    [Obsolete("Apple's verifyReceipt API is deprecated. Use IAppStoreVerificatorService instead.")]
    public interface IAppleReceiptVerificatorService
    {
        /// <summary>Verifies a receipt in the environment set in the settings. Uses verifyReceipt, which Apple has deprecated.</summary>
        Task<AppleReceiptVerificationResult> VerifyAppleReceiptAsync(string receiptData);
        /// <summary>Verifies a receipt in the production environment. Uses verifyReceipt, which Apple has deprecated.</summary>
        Task<AppleReceiptVerificationResult> VerifyAppleProductionReceiptAsync(string receiptData);
        /// <summary>Verifies a receipt in the sandbox environment. Uses verifyReceipt, which Apple has deprecated.</summary>
        Task<AppleReceiptVerificationResult> VerifyAppleSandBoxReceiptAsync(string receiptData);
    }
}