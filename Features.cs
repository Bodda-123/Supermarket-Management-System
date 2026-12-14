using System.Collections;
using System.Globalization;
using Microsoft.VisualBasic.FileIO;
using static SupermarketManagement.Database;

namespace SupermarketManagement;

internal record ProductDraft(string Sku, string Name, decimal Price, int Threshold);
internal record Entry(string Sku, int Quantity, long UnitPrice);
internal enum StoreRole { Clerk, Manager }

internal sealed class Catalog(Database db)
{
    public void Add(ProductDraft product)
    {
        if (string.IsNullOrWhiteSpace(product.Sku) || string.IsNullOrWhiteSpace(product.Name) || product.Threshold < 0)
            throw new InvalidOperationException("Enter a SKU, a name and a valid reorder threshold.");
        db.Query($"INSERT INTO products(sku,name,price,threshold) VALUES({Literal(product.Sku.Trim())},{Literal(product.Name.Trim())},{Money.Cents(product.Price)},{product.Threshold})");
    }

    public List<string[]> Products() => db.Query("SELECT sku,name,price,stock,threshold FROM products ORDER BY sku");
}

internal static class Money
{
    public static long Cents(decimal value)
    {
        if (value < 0 || value > 1_000_000m || decimal.Round(value, 2) != value)
            throw new InvalidOperationException("Enter a price from 0 to 1,000,000 with at most two decimal places.");
        return (long)(value * 100);
    }

    public static string Display(long cents) => (cents / 100m).ToString("N2");
}

internal interface IProductPricing { void Change(string sku, decimal price); }
internal sealed class ProductPricingService(Database db) : IProductPricing
{
    public void Change(string sku, decimal price) =>
        db.Query($"UPDATE products SET price={Money.Cents(price)} WHERE sku={Literal(sku)}");
}

// Proxy: check permissions before calling the real pricing service.
internal sealed class PriceAuthorizationProxy(IProductPricing target, Func<StoreRole> role) : IProductPricing
{
    public void Change(string sku, decimal price)
    {
        if (role() != StoreRole.Manager) throw new InvalidOperationException("Only a manager can change prices.");
        target.Change(sku, price);
    }
}

internal interface ISalePricingStrategy { long Calculate(long subtotal); }
internal sealed class StandardPricing : ISalePricingStrategy { public long Calculate(long subtotal) => subtotal; }

// Strategy: swap the calculation independently of sale recording.
internal sealed class PercentageDiscountPricing(decimal rate) : ISalePricingStrategy
{
    public long Calculate(long subtotal)
    {
        if (rate is < 0 or > 100) throw new InvalidOperationException("Enter a discount from 0 to 100%.");
        return (long)Math.Round(subtotal * (100 - rate) / 100, MidpointRounding.AwayFromZero);
    }
}

internal sealed class InventoryTransactions(Database db)
{
    public long Save(string kind, long? supplier, IReadOnlyList<Entry> entries, ISalePricingStrategy pricing)
    {
        if (entries.Count == 0 || entries.Any(x => x.Quantity <= 0))
            throw new InvalidOperationException("Add at least one line with a positive quantity.");

        return db.Transaction(() =>
        {
            var sale = kind == "Sale";
            // Resolve sale prices inside the same transaction used to change stock.
            var actual = entries.Select(entry =>
            {
                var row = db.Query($"SELECT price FROM products WHERE sku={Literal(entry.Sku)}");
                if (row.Count == 0) throw new InvalidOperationException($"Unknown SKU: {entry.Sku}");
                return sale ? entry with { UnitPrice = Number(row[0][0]) } : entry;
            }).ToList();

            var total = pricing.Calculate(actual.Sum(item => checked(item.Quantity * item.UnitPrice)));
            var supplierId = supplier?.ToString(CultureInfo.InvariantCulture) ?? "NULL";
            db.Query($"INSERT INTO transactions(kind,supplier,total) VALUES({Literal(kind)},{supplierId},{total})");
            var id = Number(db.Query("SELECT last_insert_rowid()")[0][0]);
            foreach (var item in actual)
            {
                var sku = Literal(item.Sku);
                var change = sale ? -item.Quantity : item.Quantity;
                db.Query($"UPDATE products SET stock=stock+({change}) WHERE sku={sku} AND stock+({change}) BETWEEN 0 AND 2147483647");
                if (db.Query("SELECT changes()")[0][0] != "1")
                    throw new InvalidOperationException($"Cannot update stock for {item.Sku}. Check available quantity.");
                db.Query($"INSERT INTO lines(txn,sku,quantity,unit_price) VALUES({id},{sku},{item.Quantity},{item.UnitPrice})");
            }
            return id;
        });
    }
}

// Facade: receiving a purchase exposes one operation to the UI.
internal sealed class PurchaseReceivingFacade(InventoryTransactions transactions)
{
    public long ReceivePurchase(long supplier, IReadOnlyList<Entry> entries) =>
        transactions.Save("Purchase", supplier, entries, new StandardPricing());
}

// Iterator: retrieve fixed-size pages with a stable descending cursor.
internal sealed class MovementHistory(Database db, string sku) : IEnumerable<string[]>
{
    public IEnumerator<string[]> GetEnumerator()
    {
        long cursor = long.MaxValue;
        while (true)
        {
            var page = db.Query($"""
                SELECT l.id,t.created,t.kind,l.quantity,t.id
                FROM lines l JOIN transactions t ON t.id=l.txn
                WHERE l.sku={Literal(sku)} AND l.id<{cursor} ORDER BY l.id DESC LIMIT 50
                """);
            if (page.Count == 0) yield break;
            foreach (var row in page)
            {
                cursor = Number(row[0]);
                yield return [row[1] + " UTC", row[2], (row[2] == "Sale" ? "-" : "+") + row[3], row[4]];
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

internal record ImportRow(long Line, ProductDraft? Product, string? Error);
internal interface IProductImportSource { IEnumerable<ImportRow> Read(); }

// Adapter: translate CSV rows to catalog drafts.
internal sealed class CsvProductImportAdapter(string path) : IProductImportSource
{
    public IEnumerable<ImportRow> Read()
    {
        using var csv = new TextFieldParser(path) { HasFieldsEnclosedInQuotes = true };
        csv.SetDelimiters(",");
        var header = csv.ReadFields() ?? [];
        if (!header.SequenceEqual(new[] { "sku", "name", "price", "threshold" }, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected header: sku,name,price,threshold");
        while (!csv.EndOfData)
        {
            var line = csv.LineNumber;
            ImportRow result;
            try
            {
                var fields = csv.ReadFields() ?? [];
                result = fields.Length == 4
                    && decimal.TryParse(fields[2], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price)
                    && int.TryParse(fields[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var threshold)
                    ? new(line, new(fields[0], fields[1], price, threshold), null)
                    : new(line, null, "Expected SKU, name, price and reorder threshold.");
            }
            catch (MalformedLineException)
            {
                result = new(line, null, "Malformed CSV row.");
            }
            yield return result;
        }
    }
}
