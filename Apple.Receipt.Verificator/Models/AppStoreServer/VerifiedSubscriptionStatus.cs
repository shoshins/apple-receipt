#nullable enable

using Apple.Receipt.Models.AppStoreServer;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Models.AppStoreServer.Internal;
using Apple.Receipt.Verificator.Services.Internal;

namespace Apple.Receipt.Verificator.Models.AppStoreServer
{
    /// <summary>
    /// The status of one auto-renewable subscription. <see cref="Transaction"/> and <see cref="RenewalInfo"/> come from data signed
    /// by Apple and verified; the other members come from the unsigned part of Apple's response, which is protected only by the
    /// HTTPS connection to Apple.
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

        /// <summary>
        /// The subscription group identifier, from the unsigned part of Apple's response. The signed value is
        /// <see cref="JWSTransactionDecodedPayload.SubscriptionGroupIdentifier"/> of <see cref="Transaction"/>.
        /// </summary>
        public string? SubscriptionGroupIdentifier { get; }

        /// <summary>
        /// Original transaction ID that identifies the subscription, from the unsigned part of Apple's response. When present it
        /// equals the signed <see cref="JWSTransactionDecodedPayload.OriginalTransactionId"/> of <see cref="Transaction"/>.
        /// </summary>
        public string? OriginalTransactionId { get; }

        /// <summary>The status as sent by Apple, from the unsigned part of Apple's response.</summary>
        public int? RawStatus { get; }

        /// <summary>The status, from the unsigned part of Apple's response; null when absent or not a known value.</summary>
        public SubscriptionStatus? Status { get; }

        /// <summary>The most recent transaction, from data signed by Apple and verified.</summary>
        public JWSTransactionDecodedPayload Transaction { get; }

        /// <summary>The renewal information, from data signed by Apple and verified; null when Apple did not include it.</summary>
        public JWSRenewalInfoDecodedPayload? RenewalInfo { get; }
    }
}
