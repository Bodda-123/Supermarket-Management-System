namespace SupermarketManagement;

// Strategy: swap the calculation independently of sale recording.
internal sealed class PercentageDiscountPricing(decimal rate) : ISalePricingStrategy
{
    public long Calculate(long subtotal)
    {
        if (rate is < 0 or > 100) throw new InvalidOperationException("Enter a discount from 0 to 100%.");
        return (long)Math.Round(subtotal * (100 - rate) / 100, MidpointRounding.AwayFromZero);
    }
}
