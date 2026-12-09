#nullable enable

using System.Runtime.Serialization;

namespace Apple.Receipt.Models.Enums.AppStoreServer
{
    /// <summary>Whether a transaction is a customer purchase or an automatic renewal (<c>transactionReason</c>).</summary>
    public enum TransactionReason
    {
        /// <summary><c>PURCHASE</c>: the customer initiated the purchase.</summary>
        [EnumMember(Value = "PURCHASE")] Purchase,

        /// <summary><c>RENEWAL</c>: the App Store renewed an auto-renewable subscription.</summary>
        [EnumMember(Value = "RENEWAL")] Renewal
    }
}
