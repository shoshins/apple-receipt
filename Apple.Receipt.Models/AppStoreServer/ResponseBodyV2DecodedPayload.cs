#nullable enable

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// A version 2 App Store server notification (decoded <c>signedPayload</c>). Exactly one of <c>data</c>, <c>summary</c>, <c>externalPurchaseToken</c>, <c>appData</c> or <c>unclaimInfo</c> is present.
    /// </summary>
    public sealed class ResponseBodyV2DecodedPayload
    {
        /// <summary>The event the notification reports. Raw value as sent (<c>notificationType</c>).</summary>
        [JsonPropertyName("notificationType")]
        public string? RawNotificationType { get; set; }

        /// <summary>The event the notification reports. Null when absent or not a known value; see <see cref="RawNotificationType"/>.</summary>
        [JsonIgnore]
        public NotificationType? NotificationType => RawValues.ToEnum<NotificationType>(RawNotificationType);

        /// <summary>Additional information about the event. Raw value as sent (<c>subtype</c>).</summary>
        [JsonPropertyName("subtype")]
        public string? RawSubtype { get; set; }

        /// <summary>Additional information about the event. Null when absent or not a known value; see <see cref="RawSubtype"/>.</summary>
        [JsonIgnore]
        public NotificationSubtype? Subtype => RawValues.ToEnum<NotificationSubtype>(RawSubtype);

        /// <summary>App metadata and signed transaction and renewal information. (<c>data</c>)</summary>
        [JsonPropertyName("data")]
        public NotificationData? Data { get; set; }

        /// <summary>The result of a request to extend renewal dates for all eligible subscribers. (<c>summary</c>)</summary>
        [JsonPropertyName("summary")]
        public NotificationSummary? Summary { get; set; }

        /// <summary>An external purchase token; present for <c>EXTERNAL_PURCHASE_TOKEN</c>. (<c>externalPurchaseToken</c>)</summary>
        [JsonPropertyName("externalPurchaseToken")]
        public ExternalPurchaseToken? ExternalPurchaseToken { get; set; }

        /// <summary>App details plus the signed app transaction; sent with <c>RESCIND_CONSENT</c>. (<c>appData</c>)</summary>
        [JsonPropertyName("appData")]
        public NotificationAppData? AppData { get; set; }

        /// <summary>The unclaimed seats of a group subscription; present for <c>UNCLAIM_SEATS</c>. (<c>unclaimInfo</c>)</summary>
        [JsonPropertyName("unclaimInfo")]
        public UnclaimInfo? UnclaimInfo { get; set; }

        /// <summary>The notification version, <c>2.0</c>. (<c>version</c>)</summary>
        [JsonPropertyName("version")]
        public string? Version { get; set; }

        /// <summary>When the App Store signed the notification. Raw value: UNIX time in milliseconds (<c>signedDate</c>).</summary>
        [JsonPropertyName("signedDate")]
        public long? RawSignedDate { get; set; }

        /// <summary>When the App Store signed the notification. Null when absent or out of range; see <see cref="RawSignedDate"/>.</summary>
        [JsonIgnore]
        public DateTimeOffset? SignedDate => RawValues.ToDate(RawSignedDate);

        /// <summary>ID of this notification; compare it to spot a notification you already handled. (<c>notificationUUID</c>)</summary>
        [JsonPropertyName("notificationUUID")]
        public string? NotificationUuid { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
