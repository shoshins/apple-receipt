#nullable enable

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>What caused a subscription to lapse (<c>expirationIntent</c>).</summary>
    public enum ExpirationIntent
    {
        /// <summary>1: the customer canceled.</summary>
        CustomerCancelled = 1,

        /// <summary>2: billing error.</summary>
        BillingError = 2,

        /// <summary>3: a price increase or offer conversion needed the customer's consent and did not get it.</summary>
        CustomerDidNotConsentToPriceIncrease = 3,

        /// <summary>4: the product wasn't available at renewal.</summary>
        ProductNotAvailable = 4,

        /// <summary>5: other reason.</summary>
        Other = 5
    }
}
