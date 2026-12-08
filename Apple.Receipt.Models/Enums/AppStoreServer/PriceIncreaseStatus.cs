#nullable enable

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>Where the customer stands on an upcoming price increase (<c>priceIncreaseStatus</c>).</summary>
    public enum PriceIncreaseStatus
    {
        /// <summary>0: a price increase needs the customer's consent and they have not answered yet.</summary>
        CustomerHasNotResponded = 0,

        /// <summary>1: the customer consented, or was notified of an increase that doesn't require consent.</summary>
        CustomerConsentedOrWasNotifiedWithoutNeedingConsent = 1
    }
}
