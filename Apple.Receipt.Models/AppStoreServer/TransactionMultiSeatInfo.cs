#nullable enable

using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using Apple.Receipt.Models.Enums.AppStoreServer;

namespace Apple.Receipt.Models.AppStoreServer
{
    /// <summary>
    /// Seat information of a multiseat purchase.
    /// </summary>
    public sealed class TransactionMultiSeatInfo
    {
        /// <summary>Who hosts the seat invitations. Raw value as sent (<c>invitationManagement</c>).</summary>
        [JsonPropertyName("invitationManagement")]
        public string? RawInvitationManagement { get; set; }

        /// <summary>Who hosts the seat invitations. Null when absent or not a known value; see <see cref="RawInvitationManagement"/>.</summary>
        [JsonIgnore]
        public InvitationManagement? InvitationManagement => RawValues.ToEnum<InvitationManagement>(RawInvitationManagement);

        /// <summary>The price tiers of the seats. (<c>priceTiers</c>)</summary>
        [JsonPropertyName("priceTiers")]
        public IReadOnlyList<MultiSeatPriceTier>? PriceTiers { get; set; }

        /// <summary>Seats removed from this transaction by a seat-based refund. (<c>revokedSeatQuantity</c>)</summary>
        [JsonPropertyName("revokedSeatQuantity")]
        public int? RevokedSeatQuantity { get; set; }

        /// <summary>Properties not modelled by this library, kept as sent.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? ExtensionData { get; set; }
    }
}
