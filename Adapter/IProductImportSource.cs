namespace SupermarketManagement;

// any import file should give us rows like this
internal interface IProductImportSource { IEnumerable<ImportRow> Read(); }
