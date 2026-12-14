namespace SupermarketManagement;

// saves and reads products
class Catalog
{
    private Database db;

    public Catalog(Database db)
    {
        this.db = db;
    }

    public void Add(ProductDraft product)
    {
        // check the data first
        if (string.IsNullOrWhiteSpace(product.Sku))
            throw new InvalidOperationException("Enter a SKU.");
        if (string.IsNullOrWhiteSpace(product.Name))
            throw new InvalidOperationException("Enter a name.");
        if (product.Threshold < 0)
            throw new InvalidOperationException("Enter a valid reorder threshold.");

        // Literal makes the text safe in SQL
        string sku = Database.Literal(product.Sku.Trim());
        string name = Database.Literal(product.Name.Trim());
        string type = Database.Literal(product.Type.ToString());
        long price = Money.Cents(product.Price);

        db.Query($"INSERT INTO products(sku, name, price, threshold, type) VALUES({sku}, {name}, {price}, {product.Threshold}, {type})");
    }

    // get all products
    public List<string[]> Products()
    {
        return db.Query("SELECT sku, name, price, stock, threshold, type FROM products ORDER BY sku");
    }

    public void ChangePrice(string sku, decimal newPrice)
    {
        long price = Money.Cents(newPrice);
        db.Query($"UPDATE products SET price = {price} WHERE sku = {Database.Literal(sku)}");
    }
}
