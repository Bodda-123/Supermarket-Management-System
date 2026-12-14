namespace SupermarketManagement;

// Factory Pattern
// creates the product based on its type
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
