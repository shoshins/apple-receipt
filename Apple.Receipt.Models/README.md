# Apple.Receipt.Models

Strongly typed models for Apple in-app purchase data:

- the App Store receipt and its in-app purchase entries, as returned by the receipt parser and the deprecated `verifyReceipt` endpoint;
- the App Store Server payloads: transactions, renewal info and App Store Server Notifications V2.

The models are used by [Apple.Receipt.Parser](https://www.nuget.org/packages/Apple.Receipt.Parser) and [Apple.Receipt.Verificator](https://www.nuget.org/packages/Apple.Receipt.Verificator). Install this package on its own only when you need the types without parsing or verification.

```
dotnet add package Apple.Receipt.Models
```

Source, documentation and issues: [github.com/shoshins/apple-receipt](https://github.com/shoshins/apple-receipt)
