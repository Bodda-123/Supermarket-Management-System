namespace SupermarketManagement;

// parent class for all products
abstract class Product
{
    protected string name;
    protected long price;   // in piastres

    public Product(string name, long price)
    {
        this.name = name;
        this.price = price;
    }

    // every product type has its own version
    public abstract long GetTotal(int quantity);
    public abstract string ShowPrice();
    public abstract string ShowQuantity(string quantity);
}
