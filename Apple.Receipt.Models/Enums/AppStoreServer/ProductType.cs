#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>Product kind of an in-app purchase (<c>type</c>).</summary>
    public enum ProductType
    {
        [EnumMember(Value = "Auto-Renewable Subscription")] AutoRenewableSubscription,
        [EnumMember(Value = "Non-Consumable")] NonConsumable,
        [EnumMember(Value = "Consumable")] Consumable,
        [EnumMember(Value = "Non-Renewing Subscription")] NonRenewingSubscription
    }
}
