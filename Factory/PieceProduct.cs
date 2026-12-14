namespace SupermarketManagement;

// product sold by the piece, like milk
class PieceProduct : Product
{
    public PieceProduct(string name, long price) : base(name, price) { }

    // price * number of pieces
    public override long GetTotal(int quantity)
    {
        return price * quantity;
    }

    // ex: 30.00 / piece
    public override string ShowPrice()
    {
        return Money.Display(price) + " / piece";
    }

    // ex: 14 pcs
    public override string ShowQuantity(string quantity)
    {
        return quantity + " pcs";
    }
}
