namespace SupermarketManagement;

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
