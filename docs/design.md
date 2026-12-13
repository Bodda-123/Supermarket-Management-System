# System design

```mermaid
classDiagram
    direction TB
    StoreForm --> Catalog
    StoreForm --> IProductPricing
    IProductPricing <|.. PriceAuthorizationProxy
    IProductPricing <|.. ProductPricingService
    PriceAuthorizationProxy --> IProductPricing : checks role and delegates
    ProductPricingService --> Database
    StoreForm --> PurchaseReceivingFacade
    PurchaseReceivingFacade --> InventoryTransactions
    StoreForm --> InventoryTransactions
    InventoryTransactions --> Database
    InventoryTransactions --> ISalePricingStrategy
    ISalePricingStrategy <|.. StandardPricing
    ISalePricingStrategy <|.. PercentageDiscountPricing
    StoreForm --> MovementHistory
    MovementHistory --> Database
    StoreForm --> IProductImportSource
    IProductImportSource <|.. CsvProductImportAdapter
    CsvProductImportAdapter --> ProductDraft
    Catalog --> ProductDraft
    Catalog --> Database
```

| Pattern | Where and why |
| --- | --- |
| Proxy | `PriceAuthorizationProxy` implements the same interface as the price service and authorizes a manager before delegating. |
| Facade | `PurchaseReceivingFacade.ReceivePurchase` gives the receipt form a single operation for purchase records, stock increments and movement history. |
| Strategy | `InventoryTransactions.Save` calls `ISalePricingStrategy` to calculate the total using standard pricing or a percentage discount. |
| Iterator | `MovementHistory` implements `IEnumerable<string[]>` and traverses the product's movements newest first using 50-row database pages and a stable cursor. |
| Adapter | `CsvProductImportAdapter` reads CSV records through `IProductImportSource`, reporting malformed rows and producing `ProductDraft` objects for `Catalog`. |

Purchases and sales use a single SQLite transaction. Transaction lines act as the stock-movement journal. Their kind comes from the parent transaction, and their product, quantity and unit price are retained. Prices are stored as integer piastres.
