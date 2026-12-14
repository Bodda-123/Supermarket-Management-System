# Supermarket Management System
## System Proposal

**Team** � Abdulrahman � Syam � Malak � Yomna � Munir  
**Platform** � C# WinForms and SQLite � Single store

### 1. Problem and objective

Store staff need to know what arrived from suppliers, what was sold, and how much stock is available. The application records purchases and sales, updates quantities, and keeps a movement history that explains each change. Staff can check low-stock products and update sale prices.

### 2. Users and screens

| Screen | What the user does |
| --- | --- |
| Products | Add a product with a unique SKU and a type (by piece or by weight), search by SKU or name, view its sale price, stock and reorder threshold, and change the sale price. |
| Suppliers and Purchases | Add suppliers, select a supplier and enter product quantities and unit costs. Confirm receipt to increase stock and record movements. |
| Sales | Select products and quantities, choose standard pricing or a percentage discount, and confirm the sale. The system checks availability before deducting stock. |
| Stock Overview | See products at or below their reorder thresholds and browse each product's stock movements from newest to oldest. |
| CSV Import | Import product names, SKUs, prices and reorder thresholds. Show row numbers for invalid or duplicate entries. Imported products are sold by piece and start with zero stock. |

**Users** � Store staff manage products and prices, record purchases and sales, and view inventory.

**Scope** � One store and one local database. Printing, barcode equipment, external payments and branch management are outside this release.

### 3. Team tasks and design patterns

| Issue | Owner | Feature and design pattern | Ready when |
| --- | --- | --- | --- |
| 1 | **Syam** | **Product catalog and product types � Factory.** `ProductFactory` receives a `ProductType` and returns a `PieceProduct` or a `WeightProduct`. The rest of the program uses the abstract `Product`. | Six pieces at 30 EGP total 180 EGP. 250 g at 200 EGP per kilo total 50 EGP. |
| 2 | **Abdulrahman** | **Suppliers and purchase receiving � Facade.** `PurchaseReceivingFacade` coordinates validation, the purchase record, inventory and movement history in one transaction. | Receiving 20 units adds 20 to inventory. An invalid purchase records no changes. |
| 3 | **Malak** | **Sales and discounts � Strategy.** `ISalePricingStrategy` lets the sales workflow choose between `StandardPricing` and `PercentageDiscountPricing`. | Six items at 30 EGP total 180 EGP, or 162 EGP with 10% off. Insufficient stock rejects the sale. |
| 4 | **Yomna** | **Stock overview and movement history � Iterator.** A movement history collection exposes an iterator that reads movements page by page and keeps paging logic out of the screen. | Low stock appears at 14 units with a threshold of 15. History shows the sale before the earlier receipt. |
| 5 | **Munir** | **Product CSV import � Adapter.** `CsvProductImportAdapter` implements `IProductImportSource` and converts CSV rows to `ProductDraft` records for the catalog. | Valid rows import at zero stock. Invalid or duplicate rows display their row numbers. |

### 4. Shared data and rules

- **Product** stores SKU, name, type, sale price, quantity and reorder threshold. Weight products are priced per kilo and counted in grams. Both manual entry and CSV import use the same SKU uniqueness rule.
- **Supplier**, **Purchase** and **PurchaseLine** identify the supplier and store the items received, quantities and unit costs.
- **Sale** and **SaleLine** record sold items, quantities and the prices applied at the time of sale.
- **StockMovement** records the product, quantity change, time and source transaction. Purchases add stock and sales deduct it.
- Save each purchase or sale together with its stock changes and movements in one SQLite transaction. If validation fails or saving fails, roll back the whole transaction.

### 5. Implementation and demo

1. Agree on shared entities and service interfaces, then create the WinForms solution and SQLite schema.
2. Create one issue and one branch per feature. Each owner implements the screen and pattern, opens a pull request linked to the issue, and shows how to verify it.
3. Integrate the product catalog and import first. Connect purchasing and sales to the shared inventory records, then connect the overview to the movement history.
4. In the demo, import Milk with a reorder threshold of 15. Receive 20 units and sell 6 with a 10% discount. Verify that stock is 14, the low-stock list includes Milk, and the movement history shows both transactions.
5. Attempt to sell 15 units and verify that no sale or inventory change is saved. Then add a product sold by weight, receive 3000 g, sell 250 g and verify that 2750 g remain.

### 6. Documentation and submission

The assignment requires a **class diagram** that shows the implemented classes and how each design pattern is applied, plus a **short explanation of where and why each pattern is used**. The five patterns must be clearly identified in code. The team form is a separate requirement.

Each owner contributes the classes, interfaces and relationships for their pattern, plus a short explanation of the feature, the reason for the pattern, and the call that uses it. The team merges these into one diagram and checks it against the final implementation. Add run instructions in the README so the team can reproduce the demo.
