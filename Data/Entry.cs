namespace SupermarketManagement;

internal record Entry(string Sku, int Quantity, long UnitPrice, ProductType Type)
{
    public Product Product => ProductFactory.CreateProduct(Type, Sku, UnitPrice);
    public long Total => Product.GetTotal(Quantity);
}
