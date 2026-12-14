using System.Collections;
using static SupermarketManagement.Database;

namespace SupermarketManagement;

// Iterator: retrieve fixed-size pages with a stable descending cursor.
internal sealed class MovementHistory(Database db, string sku) : IEnumerable<string[]>
{
    public IEnumerator<string[]> GetEnumerator()
    {
        long cursor = long.MaxValue;
        while (true)
        {
            var page = db.Query($"""
                SELECT l.id,t.created,t.kind,l.quantity,t.id
                FROM lines l JOIN transactions t ON t.id=l.txn
                WHERE l.sku={Literal(sku)} AND l.id<{cursor} ORDER BY l.id DESC LIMIT 50
                """);
            if (page.Count == 0) yield break;
            foreach (var row in page)
            {
                cursor = Number(row[0]);
                yield return [row[1] + " UTC", row[2], (row[2] == "Sale" ? "-" : "+") + row[3], row[4]];
            }
        }
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
