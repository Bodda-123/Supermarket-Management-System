# Supermarket Management System

A single-store Windows Forms application for products, purchases, sales, inventory history, and CSV imports.

## Run on Windows

Install Visual Studio with the .NET desktop development workload and the .NET 10 SDK. Clone the repository, open `SupermarketManagement.sln` and press F5. SQLite uses Windows' built-in driver and stores data under `%LOCALAPPDATA%/SupermarketManagement/store.sqlite3`.

## Demo

1. Save the following CSV and import it with **CSV import**.

```csv
sku,name,price,threshold
MILK,Milk,30.00,15
```

2. Add a supplier in **Suppliers**. In **Purchases**, add 20 units of Milk, choose the supplier, and click **Receive purchase**.
3. In **Sales**, add six units with a 10% discount. Confirm a total of 162.00 EGP. In **Stock history**, check 14 in stock and movements of −6 and +20.
4. Try selling 15 units and verify stock is still 14. Select a product and try changing its price as Clerk, then switch to Manager and try again. The role selector demonstrates authorization and is intended for classroom use.

- [Class diagram and design patterns](docs/design.md)
- [System proposal](docs/system-proposal.md)
- [Team tasks](https://github.com/Bodda-123/Supermarket-Management-System/issues)
