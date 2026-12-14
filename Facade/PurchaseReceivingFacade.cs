namespace SupermarketManagement;

// Facade Pattern
// the form calls one method to receive a purchase
internal sealed class PurchaseReceivingFacade(InventoryTransactions transactions)
{
    public long ReceivePurchase(long supplier, IReadOnlyList<Entry> entries) =>
        transactions.Save("Purchase", supplier, entries, new StandardPricing());
}
