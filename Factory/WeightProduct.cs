namespace SupermarketManagement;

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
