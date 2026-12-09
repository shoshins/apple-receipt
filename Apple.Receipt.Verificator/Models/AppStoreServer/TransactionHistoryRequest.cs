#nullable enable

using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Services.Internal;

namespace Apple.Receipt.Verificator.Models.AppStoreServer
{
    /// <summary>Product type filter of Get Transaction History (<c>productType</c>).</summary>
    public enum TransactionHistoryProductType
    {
        [EnumMember(Value = "AUTO_RENEWABLE")] AutoRenewable,

        [EnumMember(Value = "NON_RENEWABLE")] NonRenewable,

        [EnumMember(Value = "CONSUMABLE")] Consumable,

        [EnumMember(Value = "NON_CONSUMABLE")] NonConsumable
    }

    /// <summary>Sort order of Get Transaction History (<c>sort</c>), by the date a record was last modified.</summary>
    public enum TransactionHistorySort
    {
        /// <summary><c>ASCENDING</c>: oldest first, Apple's default.</summary>
        [EnumMember(Value = "ASCENDING")] Ascending,

        /// <summary><c>DESCENDING</c>: newest first.</summary>
        [EnumMember(Value = "DESCENDING")] Descending
    }

    /// <summary>
    /// Optional query parameters of Get Transaction History. Apple requires the same parameters on every page of one query.
    /// </summary>
    public sealed class TransactionHistoryRequest
    {
        /// <summary>Include transactions whose <c>purchaseDate</c> is at or after this time (<c>startDate</c>, sent in milliseconds).</summary>
        public DateTimeOffset? StartDate { get; set; }

        /// <summary>Include transactions whose <c>purchaseDate</c> is before this time (<c>endDate</c>, sent in milliseconds).</summary>
        public DateTimeOffset? EndDate { get; set; }

        /// <summary>Include only these product identifiers (<c>productId</c>, repeated).</summary>
        public IList<string> ProductIds { get; set; } = new List<string>();

        /// <summary>Include only these product types (<c>productType</c>, repeated).</summary>
        public IList<TransactionHistoryProductType> ProductTypes { get; set; } = new List<TransactionHistoryProductType>();

        /// <summary>Sort order (<c>sort</c>); Apple's default is ascending.</summary>
        public TransactionHistorySort? Sort { get; set; }

        /// <summary>Include only these subscription groups (<c>subscriptionGroupIdentifier</c>, repeated).</summary>
        public IList<string> SubscriptionGroupIdentifiers { get; set; } = new List<string>();

        /// <summary>Include only this ownership type (<c>inAppOwnershipType</c>).</summary>
        public OwnershipType? InAppOwnershipType { get; set; }

        /// <summary>True for only revoked transactions, false for only non-revoked ones (<c>revoked</c>); null for both.</summary>
        public bool? Revoked { get; set; }

        internal List<KeyValuePair<string, string>> ToQuery(string? revision)
        {
            var query = new List<KeyValuePair<string, string>>();
            if (revision is not null)
            {
                query.Add(new KeyValuePair<string, string>("revision", revision));
            }

            if (StartDate is DateTimeOffset start)
            {
                query.Add(new KeyValuePair<string, string>("startDate", start.ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }

            if (EndDate is DateTimeOffset end)
            {
                query.Add(new KeyValuePair<string, string>("endDate", end.ToUnixTimeMilliseconds().ToString(System.Globalization.CultureInfo.InvariantCulture)));
            }

            foreach (var productId in ProductIds ?? Array.Empty<string>())
            {
                query.Add(new KeyValuePair<string, string>("productId", productId));
            }

            foreach (var productType in ProductTypes ?? Array.Empty<TransactionHistoryProductType>())
            {
                query.Add(new KeyValuePair<string, string>("productType", RawValues.ToRaw(productType)));
            }

            if (Sort is TransactionHistorySort sort)
            {
                query.Add(new KeyValuePair<string, string>("sort", RawValues.ToRaw(sort)));
            }

            foreach (var group in SubscriptionGroupIdentifiers ?? Array.Empty<string>())
            {
                query.Add(new KeyValuePair<string, string>("subscriptionGroupIdentifier", group));
            }

            if (InAppOwnershipType is OwnershipType ownership)
            {
                query.Add(new KeyValuePair<string, string>("inAppOwnershipType", RawValues.ToRaw(ownership)));
            }

            if (Revoked is bool revoked)
            {
                query.Add(new KeyValuePair<string, string>("revoked", revoked ? "true" : "false"));
            }

            return query;
        }
    }
}
