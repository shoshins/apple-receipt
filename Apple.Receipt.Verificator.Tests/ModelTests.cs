#nullable enable

using System;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Apple.Receipt.Models.AppStoreServer;
using Apple.Receipt.Models.Enums.AppStoreServer;
using Apple.Receipt.Verificator.Models.AppStoreServer;
using Apple.Receipt.Verificator.Models.AppStoreServer.Internal;
using Apple.Receipt.Verificator.Models;
using Apple.Receipt.Verificator.Services.Internal;
using Xunit;

namespace Apple.Receipt.Verificator.Tests
{
    public class ModelTests
    {
        private static T Parse<T>(string json) where T : class => AppStoreJson.Deserialize<T>(Encoding.UTF8.GetBytes(json));

        private static DateTimeOffset Ms(long milliseconds) => DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);

        [Theory]
        [InlineData("transaction.json", typeof(JWSTransactionDecodedPayload))]
        [InlineData("renewal-info.json", typeof(JWSRenewalInfoDecodedPayload))]
        [InlineData("app-transaction.json", typeof(JWSAppTransactionDecodedPayload))]
        [InlineData("notification-data.json", typeof(ResponseBodyV2DecodedPayload))]
        [InlineData("notification-summary.json", typeof(ResponseBodyV2DecodedPayload))]
        [InlineData("notification-external-purchase-token.json", typeof(ResponseBodyV2DecodedPayload))]
        [InlineData("notification-app-data.json", typeof(ResponseBodyV2DecodedPayload))]
        [InlineData("notification-unclaim-info.json", typeof(ResponseBodyV2DecodedPayload))]
        [InlineData("history-response.json", typeof(HistoryResponse))]
        [InlineData("status-response.json", typeof(StatusResponse))]
        public void Samples_AreFullyModelled_AndRoundTripUnchanged(string file, Type type)
        {
            var json = TestData.Read(file);

            var model = JsonSerializer.Deserialize(json, type, AppStoreJson.Options)!;
            var written = JsonSerializer.Serialize(model, type, AppStoreJson.Options);

            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(json), JsonNode.Parse(written)), written);
            AssertNoExtensionData(JsonNode.Parse(JsonSerializer.Serialize(model, type, AppStoreJson.Options)), model);
        }

        private static void AssertNoExtensionData(JsonNode? _, object model)
        {
            // Every documented property in the samples maps to a typed property, so nothing lands in extension data.
            foreach (var value in Walk(model))
            {
                var extension = value.GetType().GetProperty("ExtensionData")?.GetValue(value);
                Assert.Null(extension);
            }
        }

        private static System.Collections.Generic.IEnumerable<object> Walk(object model)
        {
            yield return model;
            foreach (var property in model.GetType().GetProperties().Where(p => p.GetIndexParameters().Length == 0 && p.Name != "ExtensionData"))
            {
                var value = property.GetValue(model);
                if (value is null || value is string || value.GetType().IsValueType)
                {
                    continue;
                }

                if (value is System.Collections.IEnumerable items)
                {
                    foreach (var item in items)
                    {
                        if (item is not null && !(item is string))
                        {
                            foreach (var nested in Walk(item))
                            {
                                yield return nested;
                            }
                        }
                    }
                }
                else if (value.GetType().Namespace == typeof(ErrorPayload).Namespace)
                {
                    foreach (var nested in Walk(value))
                    {
                        yield return nested;
                    }
                }
            }
        }

        [Fact]
        public void Transaction_AllFields()
        {
            var t = Parse<JWSTransactionDecodedPayload>(TestData.Read("transaction.json"));

            Assert.Equal("2000000101", t.TransactionId);
            Assert.Equal("2000000100", t.OriginalTransactionId);
            Assert.Equal("3000000101", t.WebOrderLineItemId);
            Assert.Equal("com.example.app", t.BundleId);
            Assert.Equal("com.example.app.pro.monthly", t.ProductId);
            Assert.Equal("21000001", t.SubscriptionGroupIdentifier);
            Assert.Equal(1777629600000, t.RawPurchaseDate);
            Assert.Equal(Ms(1777629600000), t.PurchaseDate);
            Assert.Equal(Ms(1775034000000), t.OriginalPurchaseDate);
            Assert.Equal(Ms(1780308000000), t.ExpiresDate);
            Assert.Equal(3, t.Quantity);
            Assert.Equal("Auto-Renewable Subscription", t.RawType);
            Assert.Equal(ProductType.AutoRenewableSubscription, t.Type);
            Assert.Equal("4c1d8a52-0b8e-4f0f-9d43-2a7c5e9b1f60", t.RawAppAccountToken);
            Assert.Equal(Guid.Parse("4c1d8a52-0b8e-4f0f-9d43-2a7c5e9b1f60"), t.AppAccountToken);
            Assert.Equal(OwnershipType.Assigned, t.InAppOwnershipType);
            Assert.Equal(Ms(1777629900000), t.SignedDate);
            Assert.Equal(0, t.RawRevocationReason);
            Assert.Equal(RevocationReason.RefundedForOtherReason, t.RevocationReason);
            Assert.Equal(Ms(1779265800000), t.RevocationDate);
            Assert.Equal(RevocationType.RefundProrated, t.RevocationType);
            Assert.Equal(25000, t.RevocationPercentage);
            Assert.False(t.IsUpgraded);
            Assert.Equal(5, t.RawOfferType);
            Assert.Equal(OfferType.RetentionOffer, t.OfferType);
            Assert.Equal("keep-pro-2026", t.OfferIdentifier);
            Assert.Equal(OfferDiscountType.OneTime, t.OfferDiscountType);
            Assert.Equal("P1M", t.OfferPeriod);
            Assert.Equal("Sandbox", t.RawEnvironment);
            Assert.Equal(AppStoreEnvironment.Sandbox, t.Environment);
            Assert.Equal(TransactionReason.Renewal, t.TransactionReason);
            Assert.Equal("DEU", t.Storefront);
            Assert.Equal("143443", t.StorefrontId);
            Assert.Equal(9223372036854775000L, t.Price);
            Assert.Equal("EUR", t.Currency);
            Assert.Equal("704000000000000101", t.AppTransactionId);
            Assert.Equal("2000000050", t.PreviousOriginalTransactionId);
            Assert.Equal(BillingPlanType.Monthly, t.BillingPlanType);
            Assert.Equal(AdditionalTransactionReason.SeatAddition, t.AdditionalTransactionReason);

            var commitment = t.CommitmentInfo!;
            Assert.Equal(2, commitment.BillingPeriodNumber);
            Assert.Equal(12, commitment.TotalBillingPeriods);
            Assert.Equal(47880, commitment.CommitmentPrice);
            Assert.Equal(Ms(1809165600000), commitment.CommitmentExpiresDate);

            var seats = t.MultiSeatInfo!;
            Assert.Equal(InvitationManagement.Apple, seats.InvitationManagement);
            Assert.Equal(2, seats.RevokedSeatQuantity);
            Assert.Equal(new[] { (10, 3990L), (5, 2990L) }, seats.PriceTiers!.Select(tier => (tier.Quantity!.Value, tier.Price!.Value)));

            var commerce = t.AdvancedCommerceInfo!;
            Assert.Equal("order-77", commerce.RequestReferenceId);
            Assert.Equal(AdvancedCommercePeriod.P1Y, commerce.Period);
            Assert.Equal("TX-STD", commerce.TaxCode);
            Assert.Equal("0.19", commerce.TaxRate);
            Assert.Equal(50000, commerce.TaxExclusivePrice);
            Assert.Equal(9500, commerce.EstimatedTax);
            Assert.Equal("Studio", commerce.Descriptors!.DisplayName);
            Assert.Equal("Studio plan", commerce.Descriptors.Description);
            var item = Assert.Single(commerce.Items!);
            Assert.Equal("studio.base", item.Sku);
            Assert.Equal("Studio base", item.DisplayName);
            Assert.Equal("Base seat", item.Description);
            Assert.Equal(40000, item.Price);
            Assert.Equal(Ms(1779265800000), item.RevocationDate);
            Assert.Equal(AdvancedCommerceOfferPeriod.P3M, item.Offer!.Period);
            Assert.Equal(2, item.Offer.PeriodCount);
            Assert.Equal(30000, item.Offer.Price);
            Assert.Equal(AdvancedCommerceOfferReason.WinBack, item.Offer.Reason);
            Assert.Equal("studio.audio", item.BundleItem!.Sku);
            Assert.Equal("Audio", item.BundleItem.DisplayName);
            Assert.Equal("Audio add-on", item.BundleItem.Description);
            Assert.Equal(10000, item.BundleItem.Price);
            Assert.Equal("TX-RED", item.BundleItem.TaxCode);
            var partner = Assert.Single(item.Partners!);
            Assert.Equal("creator-9", partner.Id);
            Assert.Equal("Creator Nine", partner.Name);
            var refund = Assert.Single(item.Refunds!);
            Assert.Equal(AdvancedCommerceRefundType.Custom, refund.RefundType);
            Assert.Equal(AdvancedCommerceRefundReason.Legal, refund.RefundReason);
            Assert.Equal(1200, refund.RefundAmount);
            Assert.Equal(Ms(1779265800000), refund.RefundDate);
            Assert.Equal(1, refund.RevokedSeatQuantity);
            Assert.Equal(10, item.SeatPriceTiers![0].MaximumSeatQuantity);
            Assert.Equal(40000, item.SeatPriceTiers[0].Price);
            Assert.Null(item.SeatPriceTiers[1].MaximumSeatQuantity);
            Assert.Equal(35000, item.SeatPriceTiers[1].Price);
        }

        [Fact]
        public void RenewalInfo_AllFields()
        {
            var r = Parse<JWSRenewalInfoDecodedPayload>(TestData.Read("renewal-info.json"));

            Assert.Equal("2000000100", r.OriginalTransactionId);
            Assert.Equal("com.example.app.pro.monthly", r.ProductId);
            Assert.Equal("com.example.app.pro.yearly", r.AutoRenewProductId);
            Assert.Equal(AutoRenewStatus.Off, r.AutoRenewStatus);
            Assert.Equal(ExpirationIntent.CustomerDidNotConsentToPriceIncrease, r.ExpirationIntent);
            Assert.False(r.IsInBillingRetryPeriod);
            Assert.Equal(Ms(1780268400000), r.GracePeriodExpiresDate);
            Assert.Equal(PriceIncreaseStatus.CustomerConsentedOrWasNotifiedWithoutNeedingConsent, r.PriceIncreaseStatus);
            Assert.Equal(OfferType.WinBackOffer, r.OfferType);
            Assert.Equal("come-back-2026", r.OfferIdentifier);
            Assert.Equal(OfferDiscountType.FreeTrial, r.OfferDiscountType);
            Assert.Equal("P1W", r.OfferPeriod);
            Assert.Equal(AppStoreEnvironment.Sandbox, r.Environment);
            Assert.Equal(Ms(1777629900000), r.SignedDate);
            Assert.Equal(Ms(1775034000000), r.RecentSubscriptionStartDate);
            Assert.Equal(Ms(1780308000000), r.RenewalDate);
            Assert.Equal(47880, r.RenewalPrice);
            Assert.Equal("EUR", r.Currency);
            Assert.Equal(new[] { "come-back-2026", "come-back-2027" }, r.EligibleWinBackOfferIds);
            Assert.Equal("704000000000000101", r.AppTransactionId);
            Assert.Equal(Guid.Parse("4c1d8a52-0b8e-4f0f-9d43-2a7c5e9b1f60"), r.AppAccountToken);
            Assert.Equal(BillingPlanType.BilledUpfront, r.RenewalBillingPlanType);
            Assert.Equal(7, r.RenewalQuantity);
            Assert.Equal(AutoRenewStatus.On, r.CommitmentInfo!.CommitmentAutoRenewStatus);
            Assert.Equal("com.example.app.pro.commit", r.CommitmentInfo.CommitmentAutoRenewProductId);
            Assert.Equal(BillingPlanType.Monthly, r.CommitmentInfo.CommitmentRenewalBillingPlanType);
            Assert.Equal(Ms(1809165600000), r.CommitmentInfo.CommitmentRenewalDate);
            Assert.Equal(3990, r.CommitmentInfo.CommitmentRenewalPrice);
            var tier = Assert.Single(r.MultiSeatInfo!.RenewalPriceTiers!);
            Assert.Equal(7, tier.Quantity);
            Assert.Equal(3490, tier.Price);

            var commerce = r.AdvancedCommerceInfo!;
            Assert.Equal("ct-001", commerce.ConsistencyToken);
            Assert.Equal("order-78", commerce.RequestReferenceId);
            Assert.Equal(AdvancedCommercePeriod.P1M, commerce.Period);
            Assert.Equal("TX-STD", commerce.TaxCode);
            Assert.Equal("Studio", commerce.Descriptors!.DisplayName);
            var item = Assert.Single(commerce.Items!);
            Assert.Equal("studio.base", item.Sku);
            Assert.Equal(4000, item.Price);
            Assert.Equal(AdvancedCommerceOfferPeriod.P9M, item.Offer!.Period);
            Assert.Equal(AdvancedCommerceOfferReason.Retention, item.Offer.Reason);
            Assert.Equal("studio.audio", item.BundleItem!.Sku);
            Assert.Equal("Creator Nine", Assert.Single(item.Partners!).Name);
            Assert.Equal(AdvancedCommercePriceIncreaseStatus.Scheduled, item.PriceIncreaseInfo!.Status);
            Assert.Equal(4500, item.PriceIncreaseInfo.Price);
            Assert.Equal(new[] { "studio.audio" }, item.PriceIncreaseInfo.DependentSkus);
            Assert.Equal(3, item.SeatRenewalPriceTiers![0].MaximumSeatQuantity);
            Assert.Equal(3800, item.SeatRenewalPriceTiers[1].Price);
        }

        [Fact]
        public void AppTransaction_AllFields()
        {
            var a = Parse<JWSAppTransactionDecodedPayload>(TestData.Read("app-transaction.json"));

            Assert.Equal("com.example.app", a.BundleId);
            Assert.Equal(6400000001, a.AppAppleId);
            Assert.Equal(AppStoreEnvironment.Sandbox, a.ReceiptType);
            Assert.Equal("704000000000000101", a.AppTransactionId);
            Assert.Equal("3.1", a.OriginalApplicationVersion);
            Assert.Equal(PurchasePlatform.VisionOS, a.OriginalPlatform);
            Assert.Equal(Ms(1775034000000), a.OriginalPurchaseDate);
            Assert.Equal(Ms(1773532800000), a.PreorderDate);
            Assert.Equal(Ms(1777629900000), a.ReceiptCreationDate);
            Assert.Equal(StoreType.Consumer, a.StoreType);
        }

        [Fact]
        public void Notifications_AllFields()
        {
            var data = Parse<ResponseBodyV2DecodedPayload>(TestData.Read("notification-data.json"));
            Assert.Equal(NotificationType.ConsumptionRequest, data.NotificationType);
            Assert.Null(data.RawSubtype);
            Assert.Null(data.Subtype);
            Assert.Equal("9b0f3c2e-6a1d-4e55-8f7b-0c9d1e2f3a4b", data.NotificationUuid);
            Assert.Equal("2.0", data.Version);
            Assert.Equal(Ms(1777723200000), data.SignedDate);
            Assert.Equal("com.example.app", data.Data!.BundleId);
            Assert.Null(data.Data.AppAppleId);
            Assert.Equal("312", data.Data.BundleVersion);
            Assert.Equal(AppStoreEnvironment.Sandbox, data.Data.Environment);
            Assert.Equal(SubscriptionStatus.BillingGracePeriod, data.Data.Status);
            Assert.Equal(ConsumptionRequestReason.FulfillmentIssue, data.Data.ConsumptionRequestReason);
            Assert.Equal("placeholder.transaction.jws", data.Data.SignedTransactionInfo);
            Assert.Equal("placeholder.renewal.jws", data.Data.SignedRenewalInfo);
            Assert.Null(data.Summary);
            Assert.Null(data.ExternalPurchaseToken);
            Assert.Null(data.AppData);
            Assert.Null(data.UnclaimInfo);

            var summary = Parse<ResponseBodyV2DecodedPayload>(TestData.Read("notification-summary.json"));
            Assert.Equal(NotificationType.RenewalExtension, summary.NotificationType);
            Assert.Equal(NotificationSubtype.Summary, summary.Subtype);
            Assert.Equal(Guid.Parse("5e6f7a8b-9c0d-4e1f-8a2b-3c4d5e6f7a8b"), summary.Summary!.RequestIdentifier);
            Assert.Equal(AppStoreEnvironment.Sandbox, summary.Summary.Environment);
            Assert.Equal("com.example.app", summary.Summary.BundleId);
            Assert.Equal("com.example.app.pro.monthly", summary.Summary.ProductId);
            Assert.Equal(new[] { "DEU", "FRA" }, summary.Summary.StorefrontCountryCodes);
            Assert.Equal(1200, summary.Summary.SucceededCount);
            Assert.Equal(3, summary.Summary.FailedCount);

            var token = Parse<ResponseBodyV2DecodedPayload>(TestData.Read("notification-external-purchase-token.json"));
            Assert.Equal(NotificationType.ExternalPurchaseToken, token.NotificationType);
            Assert.Equal(NotificationSubtype.ActiveTokenReminder, token.Subtype);
            Assert.Equal("SANDBOX_6c1f0a9e-2b3c-4d5e-8f70-1a2b3c4d5e6f", token.ExternalPurchaseToken!.ExternalPurchaseId);
            Assert.Equal(Ms(1777629600000), token.ExternalPurchaseToken.TokenCreationDate);
            Assert.Equal(Ms(1780308000000), token.ExternalPurchaseToken.TokenExpirationDate);
            Assert.Equal(ExternalPurchaseTokenType.Services, token.ExternalPurchaseToken.TokenType);
            Assert.Equal(6400000001, token.ExternalPurchaseToken.AppAppleId);
            Assert.Equal("com.example.app", token.ExternalPurchaseToken.BundleId);

            var appData = Parse<ResponseBodyV2DecodedPayload>(TestData.Read("notification-app-data.json"));
            Assert.Equal(NotificationType.RescindConsent, appData.NotificationType);
            Assert.Equal("com.example.app", appData.AppData!.BundleId);
            Assert.Equal(AppStoreEnvironment.Sandbox, appData.AppData.Environment);
            Assert.Equal("placeholder.app-transaction.jws", appData.AppData.SignedAppTransactionInfo);

            var unclaim = Parse<ResponseBodyV2DecodedPayload>(TestData.Read("notification-unclaim-info.json"));
            Assert.Equal(NotificationType.UnclaimSeats, unclaim.NotificationType);
            Assert.Equal("com.example.app", unclaim.UnclaimInfo!.BundleId);
            Assert.Equal(AppStoreEnvironment.Sandbox, unclaim.UnclaimInfo.Environment);
            Assert.Equal("2000000100", unclaim.UnclaimInfo.OriginalTransactionId);
            Assert.Equal(2, unclaim.UnclaimInfo.UnclaimSeatIds!.Count);
        }

        [Fact]
        public void ApiResponses_AllFields()
        {
            var history = Parse<HistoryResponse>(TestData.Read("history-response.json"));
            Assert.Equal("com.example.app", history.BundleId);
            Assert.Equal(6400000001, history.AppAppleId);
            Assert.Equal("Sandbox", history.RawEnvironment);
            Assert.True(history.HasMore);
            Assert.Equal("rev-page-2", history.Revision);
            Assert.Equal(new[] { "placeholder.one.jws", "placeholder.two.jws" }, history.SignedTransactions);

            var status = Parse<StatusResponse>(TestData.Read("status-response.json"));
            Assert.Equal("com.example.app", status.BundleId);
            Assert.Equal(6400000001, status.AppAppleId);
            Assert.Equal("Sandbox", status.RawEnvironment);
            var group = Assert.Single(status.Data!);
            Assert.Equal("21000001", group.SubscriptionGroupIdentifier);
            var last = Assert.Single(group.LastTransactions!);
            Assert.Equal("2000000100", last.OriginalTransactionId);
            Assert.Equal(SubscriptionStatus.BillingRetry, last.Status);
            Assert.Equal("placeholder.tx.jws", last.SignedTransactionInfo);
            Assert.Equal("placeholder.ri.jws", last.SignedRenewalInfo);

            Assert.Equal("placeholder", Parse<TransactionInfoResponse>("{\"signedTransactionInfo\":\"placeholder\"}").SignedTransactionInfo);
            var error = Parse<ErrorPayload>("{\"errorCode\":4040010,\"errorMessage\":\"Not found.\"}");
            Assert.Equal(4040010, error.ErrorCode);
            Assert.Equal("Not found.", error.ErrorMessage);
        }

        [Fact]
        public void UnknownEnumValues_KeepRawValueAndHaveNoTypedValue()
        {
            var json = "{\"type\":\"Bundle Subscription\",\"inAppOwnershipType\":\"LOANED\",\"offerType\":9,\"offerDiscountType\":\"HALF_OFF\","
                + "\"transactionReason\":\"GIFT\",\"revocationReason\":7,\"revocationType\":\"REFUND_PARTIAL\",\"environment\":\"Staging\","
                + "\"billingPlanType\":\"QUARTERLY\",\"additionalTransactionReason\":\"SEAT_SWAP\",\"appAccountToken\":\"not-a-uuid\",\"expiresDate\":-9223372036854775808}";

            var t = Parse<JWSTransactionDecodedPayload>(json);

            Assert.Equal("Bundle Subscription", t.RawType);
            Assert.Null(t.Type);
            Assert.Equal("LOANED", t.RawInAppOwnershipType);
            Assert.Null(t.InAppOwnershipType);
            Assert.Equal(9, t.RawOfferType);
            Assert.Null(t.OfferType);
            Assert.Null(t.OfferDiscountType);
            Assert.Null(t.TransactionReason);
            Assert.Equal(7, t.RawRevocationReason);
            Assert.Null(t.RevocationReason);
            Assert.Null(t.RevocationType);
            Assert.Equal("Staging", t.RawEnvironment);
            Assert.Null(t.Environment);
            Assert.Null(t.BillingPlanType);
            Assert.Null(t.AdditionalTransactionReason);
            Assert.Equal("not-a-uuid", t.RawAppAccountToken);
            Assert.Null(t.AppAccountToken);
            Assert.Equal(long.MinValue, t.RawExpiresDate);
            Assert.Null(t.ExpiresDate);
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(json), JsonNode.Parse(JsonSerializer.Serialize(t, AppStoreJson.Options))));

            var notification = Parse<ResponseBodyV2DecodedPayload>("{\"notificationType\":\"SEAT_TRANSFER\",\"subtype\":\"PARTIAL\",\"data\":{\"status\":6,\"environment\":\"Sandbox\"}}");
            Assert.Equal("SEAT_TRANSFER", notification.RawNotificationType);
            Assert.Null(notification.NotificationType);
            Assert.Equal("PARTIAL", notification.RawSubtype);
            Assert.Null(notification.Subtype);
            Assert.Equal(6, notification.Data!.RawStatus);
            Assert.Null(notification.Data.Status);

            var renewal = Parse<JWSRenewalInfoDecodedPayload>("{\"autoRenewStatus\":2,\"expirationIntent\":6,\"priceIncreaseStatus\":2}");
            Assert.Null(renewal.AutoRenewStatus);
            Assert.Null(renewal.ExpirationIntent);
            Assert.Null(renewal.PriceIncreaseStatus);
            Assert.Equal(2, renewal.RawPriceIncreaseStatus);
        }

        [Fact]
        public void UnknownProperties_AreKeptInExtensionData_AndWrittenBack()
        {
            var json = TestData.Edit(TestData.Read("transaction.json"), root =>
            {
                root["futureField"] = new JsonObject { ["nested"] = new JsonArray(1, "two", null) };
                root["advancedCommerceInfo"]!["items"]![0]!["bundleItem"]!["appleProductId"] = "com.example.audio";
                root["multiSeatInfo"]!["futureCount"] = 4;
            });

            var t = Parse<JWSTransactionDecodedPayload>(json);

            Assert.Equal(JsonValueKind.Object, t.ExtensionData!["futureField"].ValueKind);
            Assert.Equal("com.example.audio", t.AdvancedCommerceInfo!.Items![0].BundleItem!.ExtensionData!["appleProductId"].GetString());
            Assert.Equal(4, t.MultiSeatInfo!.ExtensionData!["futureCount"].GetInt32());
            Assert.True(JsonNode.DeepEquals(JsonNode.Parse(json), JsonNode.Parse(JsonSerializer.Serialize(t, AppStoreJson.Options))));
        }

        [Fact]
        public void MissingAndNullFields_AreNull()
        {
            var empty = Parse<JWSTransactionDecodedPayload>("{}");
            var nulls = Parse<JWSTransactionDecodedPayload>("{\"price\":null,\"type\":null,\"purchaseDate\":null,\"commitmentInfo\":null,\"offerType\":null,\"appAccountToken\":null}");

            foreach (var t in new[] { empty, nulls })
            {
                Assert.Null(t.Price);
                Assert.Null(t.RawType);
                Assert.Null(t.Type);
                Assert.Null(t.PurchaseDate);
                Assert.Null(t.CommitmentInfo);
                Assert.Null(t.OfferType);
                Assert.Null(t.AppAccountToken);
                Assert.Null(t.ExtensionData);
            }
        }

        [Theory]
        [InlineData("{\"price\":\"10990\"}")]
        [InlineData("{\"price\":10.5}")]
        [InlineData("{\"price\":9223372036854775808}")]
        [InlineData("{\"quantity\":2147483648}")]
        [InlineData("{\"bundleId\":5}")]
        [InlineData("null")]
        [InlineData("[]")]
        public void WrongJsonTypes_AreRejected(string json)
        {
            Assert.ThrowsAny<JsonException>(() => Parse<JWSTransactionDecodedPayload>(json));
        }

        [Fact]
        public void Price_IsInt64Milliunits()
        {
            Assert.Equal(typeof(long?), typeof(JWSTransactionDecodedPayload).GetProperty(nameof(JWSTransactionDecodedPayload.Price))!.PropertyType);
            Assert.Equal(long.MaxValue, Parse<JWSTransactionDecodedPayload>("{\"price\":9223372036854775807}").Price);
            Assert.Equal(-1, Parse<JWSRenewalInfoDecodedPayload>("{\"renewalPrice\":-1}").RenewalPrice);
        }

        [Fact]
        public void DeeplyNestedJson_IsRejected()
        {
            var json = "{\"futureField\":" + new string('[', 40) + new string(']', 40) + "}";

            Assert.ThrowsAny<JsonException>(() => Parse<JWSTransactionDecodedPayload>(json));
        }

        [Fact]
        public void SubscriptionStatusItem_UnknownStatus_KeepsRawValue()
        {
            var known = Parse<LastTransactionsItem>("{\"status\":2}");
            Assert.Equal(SubscriptionStatus.Expired, known.Status);

            var unknown = Parse<LastTransactionsItem>("{\"status\":99}");
            Assert.Equal(99, unknown.RawStatus);
            Assert.Null(unknown.Status);

            var absent = Parse<LastTransactionsItem>("{}");
            Assert.Null(absent.RawStatus);
            Assert.Null(absent.Status);
        }

        [Fact]
        public void TransactionHistoryRequest_UndefinedEnumValues_AreRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new TransactionHistoryRequest { ProductTypes = new[] { (TransactionHistoryProductType)99 } }.ToQuery(null));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new TransactionHistoryRequest { Sort = (TransactionHistorySort)99 }.ToQuery(null));
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new TransactionHistoryRequest { InAppOwnershipType = (OwnershipType)99 }.ToQuery(null));
        }
    }
}
