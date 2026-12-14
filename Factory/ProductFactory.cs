namespace SupermarketManagement;

// Factory Pattern: the factory decides which product class to create
static class ProductFactory
{
    public static Product CreateProduct(ProductType type, string name, long price)
    {
        switch (type)
        {
            case ProductType.Piece:
                return new PieceProduct(name, price);
            case ProductType.Weight:
                return new WeightProduct(name, price);
            default:
                throw new InvalidOperationException("Unknown product type");
        }
    }
}
