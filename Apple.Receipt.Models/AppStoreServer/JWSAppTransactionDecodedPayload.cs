#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// Signed record of how and when the customer got the app (decoded <c>JWSAppTransaction</c>).
    /// </summary>
    public sealed class JWSAppTransactionDecodedPayload
    {
        /// <summary>The app's Apple ID, the number the App Store assigns to it. (<c>appAppleId</c>)</summary>
        [JsonPropertyName("appAppleId")]
        public long? AppAppleId { get; set; }

        /// <summary>Apple's ID for the app transaction, the customer's acquisition of the app. (<c>appTransactionId</c>)</summary>
        [JsonPropertyName("appTransactionId")]
        public string? AppTransactionId { get; set; }

        /// <summary>Bundle ID of the app the data belongs to. (<c>bundleId</c>)</summary>
        [JsonPropertyName("bundleId")]
        public string? BundleId { get; set; }

        /// <summary>App version at the customer's first purchase or download. (<c>originalApplicationVersion</c>)</summary>
        [JsonPropertyName("originalApplicationVersion")]
        public string? OriginalApplicationVersion { get; set; }

        /// <summary>The platform of the original purchase. Raw value as sent (<c>originalPlatform</c>).</summary>
        [JsonPropertyName("originalPlatform")]
        public string? RawOriginalPlatform { get; set; }

        /// <summary>The platform of the original purchase. Null when absent or not a known value; see <see cref="RawOriginalPlatform"/>.</summary>
        [JsonIgnore]
        public PurchasePlatform? OriginalPlatform => RawValues.ToEnum<PurchasePlatform>(RawOriginalPlatform);

        /// <summary>Time of the customer's first purchase or download of the app. Raw value: UNIX time in milliseconds (<c>originalPurchaseDate</c>).</summary>
        [JsonPropertyName("originalPurchaseDate")]
        public long? RawOriginalPurchaseDate { get; set; }

        /// <summary>Time of the customer's first purchase or download of the app. Null when absent or out of range; see <see cref="RawOriginalPurchaseDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? OriginalPurchaseDate => RawValues.ToDate(RawOriginalPurchaseDate);

        /// <summary>When the customer pre-ordered the app. Raw value: UNIX time in milliseconds (<c>preorderDate</c>).</summary>
        [JsonPropertyName("preorderDate")]
        public long? RawPreorderDate { get; set; }

        /// <summary>When the customer pre-ordered the app. Null when absent or out of range; see <see cref="RawPreorderDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? PreorderDate => RawValues.ToDate(RawPreorderDate);

        /// <summary>Signing time of the app transaction. Raw value: UNIX time in milliseconds (<c>receiptCreationDate</c>).</summary>
        [JsonPropertyName("receiptCreationDate")]
        public long? RawReceiptCreationDate { get; set; }

        /// <summary>Signing time of the app transaction. Null when absent or out of range; see <see cref="RawReceiptCreationDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? ReceiptCreationDate => RawValues.ToDate(RawReceiptCreationDate);

        /// <summary>Whether the app transaction was signed in sandbox or production. Raw value as sent (<c>receiptType</c>).</summary>
        [JsonPropertyName("receiptType")]
        public string? RawReceiptType { get; set; }

        /// <summary>Whether the app transaction was signed in sandbox or production. Null when absent or not a known value; see <see cref="RawReceiptType"/>.</summary>
        [JsonIgnore]
        public AppStoreEnvironment? ReceiptType => RawValues.ToEnum<AppStoreEnvironment>(RawReceiptType);

        /// <summary>Which store the app came from. Raw value as sent (<c>storeType</c>).</summary>
        [JsonPropertyName("storeType")]
        public string? RawStoreType { get; set; }

        /// <summary>Which store the app came from. Null when absent or not a known value; see <see cref="RawStoreType"/>.</summary>
        [JsonIgnore]
        public StoreType? StoreType => RawValues.ToEnum<StoreType>(RawStoreType);

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
