namespace SupermarketManagement;

// normal price, no discount
internal sealed class StandardPricing : ISalePricingStrategy { public long Calculate(long subtotal) => subtotal; }
