using System.Globalization;
using Microsoft.VisualBasic.FileIO;

namespace SupermarketManagement;

// Adapter Pattern
// changes the CSV rows to products
internal sealed class CsvProductImportAdapter(string path) : IProductImportSource
{
    public IEnumerable<ImportRow> Read()
    {
        // TextFieldParser is the ready class from .NET
        using var csv = new TextFieldParser(path) { HasFieldsEnclosedInQuotes = true };
        csv.SetDelimiters(",");
        // check the first row
        var header = csv.ReadFields() ?? [];
        if (!header.SequenceEqual(new[] { "sku", "name", "price", "threshold" }, StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("Expected header: sku,name,price,threshold");
        while (!csv.EndOfData)
        {
            var line = csv.LineNumber;
            ImportRow result;
            try
            {
                var fields = csv.ReadFields() ?? [];
                // make a product if the row is correct
                result = fields.Length == 4
                    && decimal.TryParse(fields[2], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var price)
                    && int.TryParse(fields[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var threshold)
                    ? new(line, new(fields[0], fields[1], price, threshold), null)
                    : new(line, null, "Expected SKU, name, price and reorder threshold.");
            }
            catch (MalformedLineException)
            {
                // the row is broken, continue with the next one
                result = new(line, null, "Malformed CSV row.");
            }
            yield return result;
        }
    }
}
