namespace SupermarketManagement;

// data of a new product before saving it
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
