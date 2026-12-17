# Apple.Receipt.Parser

Parses an Apple App Store receipt (base64, ASN.1 encoded PKCS #7) into `AppleAppReceipt` without calling Apple.

```
dotnet add package Apple.Receipt.Parser
```

```cs
services.RegisterAppleReceiptParser();
...
IAppleReceiptParserService parser; // resolved from DI

byte[] data = Convert.FromBase64String(receiptBase64);
AppleAppReceipt receipt = parser.GetAppleReceiptFromBytes(data);
```

Parsing does not prove the receipt came from Apple. To verify purchases, use [Apple.Receipt.Verificator](https://www.nuget.org/packages/Apple.Receipt.Verificator).

Source, documentation and issues: [github.com/shoshins/apple-receipt](https://github.com/shoshins/apple-receipt)
