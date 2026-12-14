namespace SupermarketManagement;

enum ProductType { Piece, Weight }

abstract class Product
{
    protected string name;
    protected long price;   // in piastres

    public Product(string name, long price)
    {
        this.name = name;
        this.price = price;
    }

    public abstract long GetTotal(int quantity);
    public abstract string ShowPrice();
    public abstract string ShowQuantity(string quantity);
}

// Sold by the piece
class PieceProduct : Product
{
    public PieceProduct(string name, long price) : base(name, price) { }

    public override long GetTotal(int quantity)
    {
        return price * quantity;
    }

    public override string ShowPrice()
    {
        return Money.Display(price) + " / piece";
    }

    public override string ShowQuantity(string quantity)
    {
        return quantity + " pcs";
    }
}

// Sold by weight: quantity in grams, price per kilo
class WeightProduct : Product
{
    public WeightProduct(string name, long price) : base(name, price) { }

    public override long GetTotal(int quantity)
    {
        decimal total = price * quantity / 1000m;
        return (long)Math.Round(total, MidpointRounding.AwayFromZero);
    }

    public override string ShowPrice()
    {
        return Money.Display(price) + " / kg";
    }

    public override string ShowQuantity(string quantity)
    {
        return quantity + " g";
    }
}
