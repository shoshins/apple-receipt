#nullable enable

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Apple.Receipt.Models.AppStoreServer;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Models.AppStoreServer;

namespace Apple.Receipt.Verificator.Services
{
    /// <summary>
    /// Verifies App Store signed data, and calls the App Store Server API, verifying what it returns. Every method returns verified data only.
    /// Verification failures throw <see cref="VerificationException"/>; API errors throw <see cref="AppStoreServerApiException"/>.
    /// </summary>
    public interface IAppStoreVerificatorService
    {
        /// <summary>Verifies a signed transaction (<c>JWSTransaction</c>) and checks its bundle ID and environment.</summary>
        JWSTransactionDecodedPayload VerifyTransaction(string signedTransaction);

        /// <summary>Verifies signed renewal information (<c>JWSRenewalInfo</c>) and checks its environment.</summary>
        JWSRenewalInfoDecodedPayload VerifyRenewalInfo(string signedRenewalInfo);

        /// <summary>Verifies a signed app transaction (<c>JWSAppTransaction</c>) and checks its bundle ID and environment.</summary>
        JWSAppTransactionDecodedPayload VerifyAppTransaction(string signedAppTransaction);

        /// <summary>Verifies a signed App Store Server Notification V2 (<c>signedPayload</c>). The nested signed data is not verified.</summary>
        ResponseBodyV2DecodedPayload VerifyNotification(string signedPayload);

        /// <summary>Verifies the signed transaction of a verified notification; null when it is absent.</summary>
        JWSTransactionDecodedPayload? VerifyTransaction(NotificationData data);

        /// <summary>Verifies the signed renewal information of a verified notification; null when it is absent.</summary>
        JWSRenewalInfoDecodedPayload? VerifyRenewalInfo(NotificationData data);

        /// <summary>Verifies the signed app transaction of a verified notification; null when it is absent.</summary>
        JWSAppTransactionDecodedPayload? VerifyAppTransaction(NotificationAppData appData);

        /// <summary>Fetches one transaction through the App Store Server API, then returns it verified.</summary>
        Task<JWSTransactionDecodedPayload> GetTransactionAsync(string transactionId, CancellationToken cancellationToken = default);

        /// <summary>Fetches the transaction history through the App Store Server API, page by page, and returns each transaction verified.</summary>
        IAsyncEnumerable<JWSTransactionDecodedPayload> GetTransactionHistoryAsync(string transactionId, TransactionHistoryRequest? request = null, CancellationToken cancellationToken = default);

        /// <summary>
        /// Fetches the subscription statuses through the App Store Server API. Each transaction and renewal information is signed by
        /// Apple and verified; the subscription group identifier and status are taken from the unsigned part of Apple's response.
        /// </summary>
        Task<IReadOnlyList<VerifiedSubscriptionStatus>> GetSubscriptionStatusesAsync(string transactionId, IEnumerable<SubscriptionStatus>? statuses = null, CancellationToken cancellationToken = default);
    }
}
