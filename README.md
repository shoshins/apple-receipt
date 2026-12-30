[![Quality Gate](https://sonarcloud.io/api/project_badges/measure?project=apple-receipt&metric=alert_status)](https://sonarcloud.io/project/overview?id=apple-receipt) [![Security Rating](https://sonarcloud.io/api/project_badges/measure?project=apple-receipt&metric=security_rating)](https://sonarcloud.io/project/overview?id=apple-receipt) [![Reliability Rating](https://sonarcloud.io/api/project_badges/measure?project=apple-receipt&metric=reliability_rating)](https://sonarcloud.io/project/overview?id=apple-receipt) [![Maintainability Rating](https://sonarcloud.io/api/project_badges/measure?project=apple-receipt&metric=sqale_rating)](https://sonarcloud.io/project/overview?id=apple-receipt) [![Vulnerabilities](https://sonarcloud.io/api/project_badges/measure?project=apple-receipt&metric=vulnerabilities)](https://sonarcloud.io/project/overview?id=apple-receipt) [![Bugs](https://sonarcloud.io/api/project_badges/measure?project=apple-receipt&metric=bugs)](https://sonarcloud.io/project/overview?id=apple-receipt) ![CodeRabbit Pull Request Reviews](https://img.shields.io/coderabbit/prs/github/shoshins/apple-receipt?utm_source=oss&utm_medium=github&utm_campaign=shoshins%2Fapple-receipt&labelColor=171717&color=FF570A&link=https%3A%2F%2Fcoderabbit.ai&label=CodeRabbit+Reviews)

# Project status
| Statistics        |
| ------------- |
| ![GitHub release](https://img.shields.io/github/v/release/shoshins/apple-receipt?label=Latest%20Release&sort=semver&style=for-the-badge)      |
| ![NuGet](https://img.shields.io/nuget/dt/Apple.Receipt.Models?label=.Models%20Downloads&style=for-the-badge)      |
| ![NuGet](https://img.shields.io/nuget/dt/Apple.Receipt.Parser?label=.Parser%20Downloads&style=for-the-badge)      |
| ![NuGet](https://img.shields.io/nuget/dt/Apple.Receipt.Verificator?label=.Verificator%20Downloads&style=for-the-badge)      |
| ![Build Status](https://img.shields.io/github/actions/workflow/status/shoshins/apple-receipt/ci%20master.yml?style=for-the-badge&label=CI/CD%20Build)      |
| ![Deploy Status](https://img.shields.io/github/actions/workflow/status/shoshins/apple-receipt/deploy.yml?style=for-the-badge&label=Nuget%20Deploy%20)    |
| ![Last Commit](https://img.shields.io/github/last-commit/shoshins/apple-receipt?label=Last%20Commit&style=for-the-badge)      |

This project is tested with BrowserStack

# Nuget Packages Information

## Apple Receipt Models

### Description
Describes strongly-type representation of Apple Receipt Object.
[Apple Documentation](https://developer.apple.com/library/archive/releasenotes/General/ValidateAppStoreReceipt/Chapters/ReceiptFields.html)
Also contains the App Store Server payload models (transactions, renewal info, notifications).

### Nuget information
[Link to package](https://www.nuget.org/packages/Apple.Receipt.Models/)

| Version | Downloads |
| ------------- | ------------- |
| ![Nuget](https://img.shields.io/nuget/v/Apple.Receipt.Models?style=for-the-badge) | ![NuGet](https://img.shields.io/nuget/dt/Apple.Receipt.Models?style=for-the-badge) |

### Installation:
* (Package manager): ```Install-Package Apple.Receipt.Models```
* (.Net CI): ```dotnet add package Apple.Receipt.Models```
* (Packet CLI): ```paket add Apple.Receipt.Models```

## Apple Receipt Parser

### Description
Parser for Apple Receipt that represented in base64 and encoded with ASN.1
[Anatomy of a Receipt payload encoded with ASN.1](https://www.objc.io/issues/17-security/receipt-validation/)

### Nuget information
[Link to package](https://www.nuget.org/packages/Apple.Receipt.Parser/)

| Version | Downloads |
| ------------- | ------------- |
| ![NuGet](https://img.shields.io/nuget/v/Apple.Receipt.Parser?style=for-the-badge) | ![NuGet](https://img.shields.io/nuget/dt/Apple.Receipt.Parser?style=for-the-badge) |

### Installation:
* (Package manager): ```Install-Package Apple.Receipt.Parser```
* (.Net CI): ```dotnet add package Apple.Receipt.Parser```
* (Packet CLI): ```paket add Apple.Receipt.Parser```

### How to use:
```cs

// Register DI services...
services.RegisterAppleReceiptParser();
...
// ... and resolve the service later.
IAppleReceiptParserService parserService;
...
// Get your base64 Apple Receipt
const string appleAppReceipt = "{receipt_base64_string}";
// Convert to Bytes
byte[] data = Convert.FromBase64String(appleAppReceipt);
// Get parsed receipt
AppleAppReceipt receipt = parserService.GetAppleReceiptFromBytes(data);
```

## Apple Receipt Verificator

### Description
Verifies data signed by the App Store (transactions, renewal info, notifications) and calls the App Store Server API.
Replaces receipt verification through the deprecated `verifyReceipt` endpoint: [how it works](docs/verification.md).

### Nuget information
[Link to package](https://www.nuget.org/packages/Apple.Receipt.Verificator/)

| Version | Downloads |
| ------------- | ------------- |
| ![NuGet](https://img.shields.io/nuget/v/Apple.Receipt.Verificator?style=for-the-badge) | ![NuGet](https://img.shields.io/nuget/dt/Apple.Receipt.Verificator?style=for-the-badge) |

### Installation:
* (Package manager): ```Install-Package Apple.Receipt.Verificator```
* (.Net CI): ```dotnet add package Apple.Receipt.Verificator ```
* (Packet CLI): ```paket add Apple.Receipt.Verificator```

### How to use: App Store Server API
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
IAppStoreVerificatorService verificator;
...
// Signed transaction sent by the app (StoreKit 2 jwsRepresentation).
JWSTransactionDecodedPayload purchase = verificator.VerifyTransaction(signedTransactionFromApp);

// Current state of a transaction from Apple. The result is verified as well.
JWSTransactionDecodedPayload current = await verificator.GetTransactionAsync(purchase.TransactionId);

// App Store Server Notification V2.
ResponseBodyV2DecodedPayload notification = verificator.VerifyNotification(signedPayload);
if (notification.NotificationType == NotificationType.Refund && notification.Data != null)
{
    JWSTransactionDecodedPayload? refunded = verificator.VerifyTransaction(notification.Data);
}
```
Verification throws `VerificationException` when the data is not signed by Apple or belongs to another app or environment.
App Store Server Notifications are received on an HTTPS endpoint of your backend; you set its URL in App Store Connect.
A working endpoint is in [AppStoreNotificationsController.cs](Apple.Receipt.Example/Controllers/AppStoreNotificationsController.cs).

### Testing against Apple's sandbox
The sandbox tests call Apple's real sandbox servers with your own key: an In-App Purchase key or an App Store Connect API key. Without these variables they are skipped.
* `APPLE_SANDBOX_ISSUER_ID`, `APPLE_SANDBOX_KEY_ID`, `APPLE_SANDBOX_BUNDLE_ID`
* `APPLE_SANDBOX_PRIVATE_KEY_PATH`: path to the `.p8` key file
* `APPLE_SANDBOX_TRANSACTION_ID` (optional): a transaction ID from a sandbox purchase

The test notification check also needs a sandbox App Store Server Notifications URL set in App Store Connect.
```
dotnet test --filter "Category=Sandbox"
```

### How to use: verifyReceipt (deprecated)
Apple deprecated the `verifyReceipt` endpoint this flow calls. It still works; use the App Store Server API flow above for new code.

Apple Receipt Validator using Apple App Store.
Two step verification: pre-validation that can be customized and App Store verification.
[Apple Receipt Validation with App Store documentation](https://developer.apple.com/library/archive/releasenotes/General/ValidateAppStoreReceipt/Chapters/ValidateRemotely.html)

```cs
// (Optional) You can create implementation of custom validation process:
services.AddScoped<IAppleReceiptCustomVerificatorService, AppleReceiptCustomVerificatorService>();
...
// Fill settings:
services.RegisterAppleReceiptVerificator(x =>
{
    x.VerifyReceiptSharedSecret = "XXXX"; // Apple Shared Secret Key
    x.VerificationType = AppleReceiptVerificationType.Sandbox; // Verification Type: Sandbox / Production
    x.AllowedBundleIds = new[] {"com.mbaasy.ios.demo"}; // Array with allowed bundle ids
});
...
// ... and resolve the service later.
IAppleReceiptVerificatorService verificator;
...

// Usage option 1. Apple recommends you use that behaviour: https://developer.apple.com/documentation/storekit/in-app_purchase/validating_receipts_with_the_app_store
// Like 'Check on prod and in case of 21004 check on sandbox'. 
// BUT I CANNOT RECOMMEND THAT WAY, because Production Server cannot switch to Sandbox based on Apple Response.
// Intruder would be able to send Sandbox data to your Server and get the Success response.
// I Recommend the second/third options.
AppleReceiptVerificationResult result = await verificator.VerifyAppleProductionReceiptAsync(appleAppReceipt).ConfigureAwait(false);
if (result.Status == IAPVerificationResponseStatus.TestReceiptOnProd)
{
    result = await verificator.VerifyAppleSandBoxReceiptAsync(appleAppReceipt).ConfigureAwait(false);
}

// Usage option 2. Determine if the Server was requested from Preview environment
// Or App belongs to Not published apps (based on version for example).
var isPreviewEnvironmentOrAppIsBelongsToUnpublishedBasedOnSomePattern = true;
result = isPreviewEnvironmentOrAppIsBelongsToUnpublishedBasedOnSomePattern
    ? await verificator.VerifyAppleSandBoxReceiptAsync(appleAppReceipt).ConfigureAwait(false)
    : await verificator.VerifyAppleProductionReceiptAsync(appleAppReceipt).ConfigureAwait(false);

// Usage option 3. Btw, you still has previous option to setup usage in the configuration during a Server Init step.
result = await verificator.VerifyAppleReceiptAsync(appleAppReceipt).ConfigureAwait(false);

// OBSOLETE USAGE (Just for Backward Compatibity):
var verificationStatus = verificationResult.Status;
var verificationReceipt = verificationResult.Receipt;
var verificationMessage = verificationResult.Message;

// USAGE (Full Apple Response Info):
var verificationStatus = verificationResult.AppleVerificationResponse.StatusCode;
var verificationReceipt = verificationResult.AppleVerificationResponse.Receipt;
var verificationLatestReceiptInfo = verificationResult.AppleVerificationResponse.LatestReceiptInfo;
var verificationPendingRenewalInfo = verificationResult.AppleVerificationResponse.PendingRenewalInfo;
var verificationMessage = verificationResult.Message;

```

[Sponsored by Snyk](https://snyk.io/)
