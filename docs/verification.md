# Purchase verification

## Why verifyReceipt is replaced

The old flow in `Apple.Receipt.Verificator` sends the receipt and a shared secret to Apple's `verifyReceipt` endpoint and trusts the JSON that comes back.

Apple has deprecated that endpoint and the receipt format with it. Both still work, but everything Apple has added since exists only in the new system. Apps built with StoreKit 2 no longer produce a receipt at all: they hand the server a transaction that Apple has signed.

Both flows are in `Apple.Receipt.Verificator`. The old one still works; use the new one for new code.

## How verification works

All steps go through `IAppStoreVerificatorService`, registered by `RegisterAppleReceiptVerificator` and configured in `AppleReceiptVerificationSettings`.

**At purchase.** The app sends an Apple-signed transaction to your backend. `VerifyTransaction` validates the signature, the certificate chain, the bundle ID (`BundleId`) and the environment (`VerificationType`) without calling the App Store Server API, and returns a `JWSTransactionDecodedPayload`. Online certificate revocation checks are on by default (`EnableOnlineChecks`).

**On demand.** Your backend gets a transaction (`GetTransactionAsync`), the purchase history (`GetTransactionHistoryAsync`) or the subscription status (`GetSubscriptionStatusesAsync`) from Apple, using JWT authentication (`IssuerId`, `KeyId`, `PrivateKey`). The signed data Apple returns is verified the same way before you get it.

**Over time.** Apple posts App Store Server Notifications V2 to an HTTPS endpoint of your backend for renewals, refunds, expirations and other lifecycle events. You set the endpoint URL in App Store Connect. The request body has one field, `signedPayload`: pass it to `VerifyNotification`, which verifies the notification and returns a `ResponseBodyV2DecodedPayload`. `VerifyTransaction(notification.Data)` and `VerifyRenewalInfo(notification.Data)` verify the signed data inside it. Apple can deliver the same notification more than once, so store `NotificationUuid` together with the state change, skip notifications already processed and still answer 200.

Anything that fails a check throws `VerificationException`. An error answer from Apple throws `AppStoreServerApiException`.

Production and Sandbox are strictly isolated, with no automatic fallback.

For legacy receipts, read the transaction ID with `Apple.Receipt.Parser` (`IAppleReceiptParserService.GetAppleReceiptFromBytes`, then `AppleInAppPurchaseReceipt.TransactionId`) and get the verified transaction with `GetTransactionAsync`. No app update is needed as long as the transaction ID can be read from the receipt.
