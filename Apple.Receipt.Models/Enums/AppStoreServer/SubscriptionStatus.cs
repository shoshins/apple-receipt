#nullable enable

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>State of an auto-renewable subscription, such as active or expired (<c>status</c>).</summary>
    public enum SubscriptionStatus
    {
        /// <summary>1: active.</summary>
        Active = 1,

        /// <summary>2: expired.</summary>
        Expired = 2,

        /// <summary>3: in a billing retry period.</summary>
        BillingRetry = 3,

        /// <summary>4: in a billing grace period.</summary>
        BillingGracePeriod = 4,

        /// <summary>5: revoked.</summary>
        Revoked = 5
    }
}
