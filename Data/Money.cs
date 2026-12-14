namespace SupermarketManagement;

// we save prices in piastres
internal static class Money
{
    // ex: 12.50 -> 1250
    public static long Cents(decimal value)
    {
        if (value < 0 || value > 1_000_000m || decimal.Round(value, 2) != value)
            throw new InvalidOperationException("Enter a price from 0 to 1,000,000 with at most two decimal places.");
        return (long)(value * 100);
    }

    // ex: 1250 -> 12.50
    public static string Display(long cents) => (cents / 100m).ToString("N2");
}
