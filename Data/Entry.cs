namespace SupermarketManagement;

// one line in a purchase or a sale
internal record Entry(string Sku, int Quantity, long UnitPrice, ProductType Type)
{
    // get the product from the factory
    public Product Product => ProductFactory.CreateProduct(Type, Sku, UnitPrice);
    public long Total => Product.GetTotal(Quantity);
}
