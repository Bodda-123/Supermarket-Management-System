namespace SupermarketManagement;

// one row from the file, a product or an error
internal record ImportRow(long Line, ProductDraft? Product, string? Error);
