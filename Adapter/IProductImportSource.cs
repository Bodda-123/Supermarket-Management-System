namespace SupermarketManagement;

internal interface IProductImportSource { IEnumerable<ImportRow> Read(); }
