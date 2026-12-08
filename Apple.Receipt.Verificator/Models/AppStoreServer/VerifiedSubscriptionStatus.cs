#nullable enable

using Apple.Receipt.Models.AppStoreServer;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Models.AppStoreServer.Internal;
using Apple.Receipt.Verificator.Services.Internal;

namespace Apple.Receipt.Verificator.Models.AppStoreServer
{
    /// <summary>
    /// The status of one auto-renewable subscription with its verified, decoded transaction and renewal information.
    /// </summary>
    public sealed class VerifiedSubscriptionStatus
    {
        internal VerifiedSubscriptionStatus(string? subscriptionGroupIdentifier, LastTransactionsItem item, JWSTransactionDecodedPayload transaction, JWSRenewalInfoDecodedPayload? renewalInfo)
        {
            SubscriptionGroupIdentifier = subscriptionGroupIdentifier;
            OriginalTransactionId = item.OriginalTransactionId;
            RawStatus = item.RawStatus;
            Status = item.Status;
            Transaction = transaction;
            RenewalInfo = renewalInfo;
        }

        /// <summary>The subscription group identifier.</summary>
        public string? SubscriptionGroupIdentifier { get; }

        /// <summary>Original transaction ID that identifies the subscription.</summary>
        public string? OriginalTransactionId { get; }

        /// <summary>The status as sent by Apple.</summary>
        public int? RawStatus { get; }

        /// <summary>The status; null when absent or not a known value.</summary>
        public SubscriptionStatus? Status { get; }

        /// <summary>The verified most recent transaction.</summary>
        public JWSTransactionDecodedPayload Transaction { get; }

        /// <summary>The verified renewal information; null when Apple did not include it.</summary>
        public JWSRenewalInfoDecodedPayload? RenewalInfo { get; }
    }
}
