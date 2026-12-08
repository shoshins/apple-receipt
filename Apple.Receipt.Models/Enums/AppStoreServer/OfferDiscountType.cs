#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>How the customer pays for an offer (<c>offerDiscountType</c>).</summary>
    public enum OfferDiscountType
    {
        [EnumMember(Value = "FREE_TRIAL")] FreeTrial,

        [EnumMember(Value = "PAY_AS_YOU_GO")] PayAsYouGo,

        [EnumMember(Value = "PAY_UP_FRONT")] PayUpFront,

        /// <summary><c>ONE_TIME</c>: a one-off offer on a product that is not an auto-renewable subscription.</summary>
        [EnumMember(Value = "ONE_TIME")] OneTime
    }
}
