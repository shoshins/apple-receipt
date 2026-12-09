#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Apple.Receipt.Models.AppStoreServer;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Models.AppStoreServer;
using Apple.Receipt.Verificator.Services.Internal;

namespace Apple.Receipt.Verificator.Services
{
    internal sealed class AppStoreVerificatorService : IAppStoreVerificatorService
    {
        private readonly Func<SignedDataVerifier> _verifier;
        private readonly Func<AppStoreServerClient> _client;

        // The verifier and client are obtained on first use, so verifying works without the API credentials.
        public AppStoreVerificatorService(Func<SignedDataVerifier> verifier, Func<AppStoreServerClient> client)
        {
            _verifier = verifier ?? throw new ArgumentNullException(nameof(verifier));
            _client = client ?? throw new ArgumentNullException(nameof(client));
        }

        public JWSTransactionDecodedPayload VerifyTransaction(string signedTransaction) =>
            _verifier().VerifyAndDecodeTransaction(signedTransaction);

        public JWSRenewalInfoDecodedPayload VerifyRenewalInfo(string signedRenewalInfo) =>
            _verifier().VerifyAndDecodeRenewalInfo(signedRenewalInfo);

        public JWSAppTransactionDecodedPayload VerifyAppTransaction(string signedAppTransaction) =>
            _verifier().VerifyAndDecodeAppTransaction(signedAppTransaction);

        public ResponseBodyV2DecodedPayload VerifyNotification(string signedPayload) =>
            _verifier().VerifyAndDecodeNotification(signedPayload);

        public JWSTransactionDecodedPayload? VerifyTransaction(NotificationData data) =>
            _verifier().VerifyAndDecodeTransaction(data);

        public JWSRenewalInfoDecodedPayload? VerifyRenewalInfo(NotificationData data) =>
            _verifier().VerifyAndDecodeRenewalInfo(data);

        public JWSAppTransactionDecodedPayload? VerifyAppTransaction(NotificationAppData appData) =>
            _verifier().VerifyAndDecodeAppTransaction(appData);

        // The Get* methods are async so that a missing configuration surfaces through the returned task or enumerator.
        public async Task<JWSTransactionDecodedPayload> GetTransactionAsync(string transactionId, CancellationToken cancellationToken = default) =>
            await _client().GetTransactionAsync(transactionId, cancellationToken).ConfigureAwait(false);

        public async IAsyncEnumerable<JWSTransactionDecodedPayload> GetTransactionHistoryAsync(string transactionId, TransactionHistoryRequest? request = null, [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            await foreach (var transaction in _client().GetTransactionsAsync(transactionId, request, cancellationToken).ConfigureAwait(false))
            {
                yield return transaction;
            }
        }

        public async Task<IReadOnlyList<VerifiedSubscriptionStatus>> GetSubscriptionStatusesAsync(string transactionId, IEnumerable<SubscriptionStatus>? statuses = null, CancellationToken cancellationToken = default) =>
            await _client().GetSubscriptionStatusesAsync(transactionId, statuses, cancellationToken).ConfigureAwait(false);
    }
}
