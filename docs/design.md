# System design

```mermaid
classDiagram
    direction TB

    class StoreForm {
        -Catalog catalog
        -InventoryTransactions transactions
        -PurchaseReceivingFacade receiving
    }
    class Database {
        +Query(sql) List
        +Transaction(action) T
        +Literal(value)$ string
    }
    class Catalog {
        -Database db
        +Add(ProductDraft product) void
        +Products() List
        +ChangePrice(string sku, decimal newPrice) void
    }
    class ProductDraft {
        +string Sku
        +string Name
        +decimal Price
        +int Threshold
        +ProductType Type
    }

    class ProductType {
        <<enumeration>>
        Piece
        Weight
    }
    class Product {
        <<abstract>>
        #string name
        #long price
        +GetTotal(int quantity)* long
        +ShowPrice()* string
        +ShowQuantity(string quantity)* string
    }
    class PieceProduct {
        +GetTotal(int quantity) long
        +ShowPrice() string
        +ShowQuantity(string quantity) string
    }
    class WeightProduct {
        +GetTotal(int quantity) long
        +ShowPrice() string
        +ShowQuantity(string quantity) string
    }
    class ProductFactory {
        <<static>>
        +CreateProduct(ProductType type, string name, long price)$ Product
    }
    class Entry {
        +string Sku
        +int Quantity
        +long UnitPrice
        +ProductType Type
        +Product Product
        +long Total
    }

    class PurchaseReceivingFacade {
        +ReceivePurchase(long supplier, entries) long
    }
    class InventoryTransactions {
        +Save(string kind, supplier, entries, ISalePricingStrategy pricing) long
    }
    class ISalePricingStrategy {
        <<interface>>
        +Calculate(long subtotal) long
    }
    class StandardPricing {
        +Calculate(long subtotal) long
    }
    class PercentageDiscountPricing {
        -decimal rate
        +Calculate(long subtotal) long
    }
    class IEnumerable {
        <<interface>>
        +GetEnumerator() IEnumerator
    }
    class MovementHistory {
        -string sku
        +GetEnumerator() IEnumerator
    }
    class IProductImportSource {
        <<interface>>
        +Read() IEnumerable
    }
    class CsvProductImportAdapter {
        -string path
        +Read() IEnumerable
    }

    note for ProductFactory "Factory pattern"
    note for PurchaseReceivingFacade "Facade pattern"
    note for ISalePricingStrategy "Strategy pattern"
    note for MovementHistory "Iterator pattern"
    note for CsvProductImportAdapter "Adapter pattern"

    Product <|-- PieceProduct
    Product <|-- WeightProduct
    ProductFactory ..> PieceProduct : creates
    ProductFactory ..> WeightProduct : creates
    ProductFactory ..> ProductType : switches on
    StoreForm ..> ProductFactory : asks for a product
    Entry ..> ProductFactory : asks for a product
    Entry ..> Product : uses

    StoreForm --> Catalog
    Catalog --> Database
    Catalog ..> ProductDraft

    StoreForm --> PurchaseReceivingFacade
    StoreForm --> InventoryTransactions
    PurchaseReceivingFacade --> InventoryTransactions
    InventoryTransactions --> Database
    InventoryTransactions ..> Entry
    InventoryTransactions ..> ISalePricingStrategy
    ISalePricingStrategy <|.. StandardPricing
    ISalePricingStrategy <|.. PercentageDiscountPricing

    StoreForm ..> MovementHistory
    IEnumerable <|.. MovementHistory
    MovementHistory --> Database

    StoreForm ..> IProductImportSource
    IProductImportSource <|.. CsvProductImportAdapter
    CsvProductImportAdapter ..> ProductDraft : creates
```

| Pattern | Where and why |
| --- | --- |
| Factory (Simple Factory) | `ProductFactory.CreateProduct` switches on `ProductType` and returns a `PieceProduct` or a `WeightProduct`. Screens and transactions only use the abstract `Product`, and each product calculates its own total: by piece, or by grams at a price per kilo. |
| Facade | `PurchaseReceivingFacade.ReceivePurchase` gives the receipt form a single operation for purchase records, stock increments and movement history. |
| Strategy | `InventoryTransactions.Save` calls `ISalePricingStrategy` to calculate the total using standard pricing or a percentage discount. |
| Iterator | `MovementHistory` implements `IEnumerable<string[]>` and traverses the product's movements newest first using 50-row database pages and a stable cursor. |
| Adapter | `CsvProductImportAdapter` reads CSV records through `IProductImportSource`, reporting malformed rows and producing `ProductDraft` objects for `Catalog`. |

Purchases and sales use a single SQLite transaction. Transaction lines act as the stock-movement journal. Their kind comes from the parent transaction, and their product, quantity and unit price are retained. Prices are stored as integer piastres.
