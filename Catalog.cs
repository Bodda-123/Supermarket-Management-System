namespace SupermarketManagement;

// The data entered for a new product
class ProductDraft
{
    public string Sku { get; }
    public string Name { get; }
    public decimal Price { get; }
    public int Threshold { get; }
    public ProductType Type { get; }

    public ProductDraft(string sku, string name, decimal price, int threshold, ProductType type = ProductType.Piece)
    {
        Sku = sku;
        Name = name;
        Price = price;
        Threshold = threshold;
        Type = type;
    }
}

// Saves and reads products
class Catalog
{
    private Database db;

    public Catalog(Database db)
    {
        this.db = db;
    }

    public void Add(ProductDraft product)
    {
        if (string.IsNullOrWhiteSpace(product.Sku))
            throw new InvalidOperationException("Enter a SKU.");
        if (string.IsNullOrWhiteSpace(product.Name))
            throw new InvalidOperationException("Enter a name.");
        if (product.Threshold < 0)
            throw new InvalidOperationException("Enter a valid reorder threshold.");

        // Literal makes user text safe inside SQL
        string sku = Database.Literal(product.Sku.Trim());
        string name = Database.Literal(product.Name.Trim());
        string type = Database.Literal(product.Type.ToString());
        long price = Money.Cents(product.Price);

        db.Query($"INSERT INTO products(sku, name, price, threshold, type) VALUES({sku}, {name}, {price}, {product.Threshold}, {type})");
    }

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
