using System.Collections;
using static SupermarketManagement.Database;

namespace SupermarketManagement;

// Iterator Pattern
// goes through the movements of one product, newest first
internal sealed class MovementHistory(Database db, string sku) : IEnumerable<string[]>
{
    public IEnumerator<string[]> GetEnumerator()
    {
        // id of the last row we read
        long cursor = long.MaxValue;
        while (true)
        {
            // get the next 50 rows
            var page = db.Query($"""
                SELECT l.id,t.created,t.kind,l.quantity,t.id
                FROM lines l JOIN transactions t ON t.id=l.txn
                WHERE l.sku={Literal(sku)} AND l.id<{cursor} ORDER BY l.id DESC LIMIT 50
                """);
            // no more rows
            if (page.Count == 0) yield break;
            foreach (var row in page)
            {
                cursor = Number(row[0]);
                // return one row at a time
                yield return [row[1] + " UTC", row[2], (row[2] == "Sale" ? "-" : "+") + row[3], row[4]];
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
