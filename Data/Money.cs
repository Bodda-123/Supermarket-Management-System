namespace SupermarketManagement;

internal static class Money
{
    public static long Cents(decimal value)
    {
        if (value < 0 || value > 1_000_000m || decimal.Round(value, 2) != value)
            throw new InvalidOperationException("Enter a price from 0 to 1,000,000 with at most two decimal places.");
        return (long)(value * 100);
    }

    public static string Display(long cents) => (cents / 100m).ToString("N2");
}
