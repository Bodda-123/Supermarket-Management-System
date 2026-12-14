namespace SupermarketManagement;

// Strategy Pattern
// all pricing classes use this method
internal interface ISalePricingStrategy { long Calculate(long subtotal); }
