namespace SupermarketManagement;

// product sold by weight, like cheese
// quantity in grams, price for 1 kilo
class WeightProduct : Product
{
    public WeightProduct(string name, long price) : base(name, price) { }

    public override long GetTotal(int quantity)
    {
        // 1 kilo = 1000 grams
        decimal total = price * quantity / 1000m;
        return (long)Math.Round(total, MidpointRounding.AwayFromZero);
    }

    // ex: 200.00 / kg
    public override string ShowPrice()
    {
        return Money.Display(price) + " / kg";
    }

    // ex: 250 g
    public override string ShowQuantity(string quantity)
    {
        return quantity + " g";
    }
}
