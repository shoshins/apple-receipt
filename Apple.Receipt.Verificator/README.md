# Apple.Receipt.Verificator

Verifies data signed by the App Store (transactions, renewal info, App Store Server Notifications V2) and calls the App Store Server API. The signature chain is checked against Apple's root certificate, which is embedded in the package.

```
dotnet add package Apple.Receipt.Verificator
```

```cs
services.RegisterAppleReceiptVerificator(x =>
{
    x.VerificationType = AppleReceiptVerificationType.Sandbox;
    x.BundleId = "com.example.app";
    x.AppAppleId = 6400000001; // required for Production
    // Needed only for calls to the App Store Server API:
    x.IssuerId = issuerId;
    x.KeyId = keyId;
    x.PrivateKey = privateKeyPem; // content of the .p8 file, keep it in a secret store
});
...
IAppStoreVerificatorService verificator; // resolved from DI

// Signed transaction sent by the app (StoreKit 2 jwsRepresentation).
JWSTransactionDecodedPayload purchase = verificator.VerifyTransaction(signedTransactionFromApp);

// Current state of the transaction from Apple, verified as well.
JWSTransactionDecodedPayload current = await verificator.GetTransactionAsync(purchase.TransactionId);

// App Store Server Notification V2.
ResponseBodyV2DecodedPayload notification = verificator.VerifyNotification(signedPayload);
```

Verification throws `VerificationException` when the data is not signed by Apple or belongs to another app or environment.

Receipt verification through Apple's deprecated `verifyReceipt` endpoint is still available through `IAppleReceiptVerificatorService`; use the App Store Server API for new code.

Source, documentation and issues: [github.com/shoshins/apple-receipt](https://github.com/shoshins/apple-receipt)
