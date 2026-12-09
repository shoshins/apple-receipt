#nullable enable

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>Why the App Store refunded or revoked a transaction (<c>revocationReason</c>).</summary>
    public enum RevocationReason
    {
        /// <summary>0: refund for some other reason, such as a purchase made by mistake.</summary>
        RefundedForOtherReason = 0,

        /// <summary>1: refund because of a real or perceived problem with the app.</summary>
        RefundedDueToIssue = 1
    }
}
