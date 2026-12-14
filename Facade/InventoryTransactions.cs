using System.Globalization;
using static SupermarketManagement.Database;

namespace SupermarketManagement;

// saves purchases and sales
internal sealed class InventoryTransactions(Database db)
{
    public long Save(string kind, long? supplier, IReadOnlyList<Entry> entries, ISalePricingStrategy pricing)
    {
        if (entries.Count == 0 || entries.Any(x => x.Quantity <= 0))
            throw new InvalidOperationException("Add at least one line with a positive quantity.");

        // save everything or nothing
        return db.Transaction(() =>
        {
            var sale = kind == "Sale";
            // get the type and the current price from the database
            var actual = entries.Select(entry =>
            {
                var row = db.Query($"SELECT price,type FROM products WHERE sku={Literal(entry.Sku)}");
                if (row.Count == 0) throw new InvalidOperationException($"Unknown SKU: {entry.Sku}");
                var typed = entry with { Type = Enum.Parse<ProductType>(row[0][1]) };
                return sale ? typed with { UnitPrice = Number(row[0][0]) } : typed;
            }).ToList();

            // total after the discount
            var total = pricing.Calculate(actual.Sum(item => item.Total));
            var supplierId = supplier?.ToString(CultureInfo.InvariantCulture) ?? "NULL";
            // save the transaction
            db.Query($"INSERT INTO transactions(kind,supplier,total) VALUES({Literal(kind)},{supplierId},{total})");
            var id = Number(db.Query("SELECT last_insert_rowid()")[0][0]);
            foreach (var item in actual)
            {
                var sku = Literal(item.Sku);
                // sale decreases the stock, purchase increases it
                var change = sale ? -item.Quantity : item.Quantity;
                db.Query($"UPDATE products SET stock=stock+({change}) WHERE sku={sku} AND stock+({change}) BETWEEN 0 AND 2147483647");
                // not enough stock
                if (db.Query("SELECT changes()")[0][0] != "1")
                    throw new InvalidOperationException($"Cannot update stock for {item.Sku}. Check available quantity.");
                // save the line
                db.Query($"INSERT INTO lines(txn,sku,quantity,unit_price) VALUES({id},{sku},{item.Quantity},{item.UnitPrice})");
            }
            return id;
        });
    }
}
