using System.Globalization;
using System.Runtime.InteropServices;

namespace SupermarketManagement;

// opens the SQLite database and runs the queries
internal sealed class Database : IDisposable
{
    private IntPtr handle;
    public Database(string path)
    {
        var status = Open(path, out handle, 6, IntPtr.Zero);
        if (status != 0)
        {
            Dispose();
            throw new InvalidOperationException("Could not open the SQLite database.");
        }
        // create the tables the first time
        Query("""
            PRAGMA foreign_keys = ON;
            PRAGMA busy_timeout = 5000;
            CREATE TABLE IF NOT EXISTS products (
                sku TEXT PRIMARY KEY COLLATE NOCASE, name TEXT NOT NULL,
                price INTEGER NOT NULL CHECK(price >= 0),
                stock INTEGER NOT NULL DEFAULT 0 CHECK(stock >= 0),
                threshold INTEGER NOT NULL CHECK(threshold >= 0),
                type TEXT NOT NULL DEFAULT 'Piece' CHECK(type IN ('Piece','Weight')));
            CREATE TABLE IF NOT EXISTS suppliers (id INTEGER PRIMARY KEY, name TEXT NOT NULL, contact TEXT NOT NULL);
            CREATE TABLE IF NOT EXISTS transactions (
                id INTEGER PRIMARY KEY, kind TEXT NOT NULL, supplier INTEGER REFERENCES suppliers(id),
                total INTEGER NOT NULL, created TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP);
            CREATE TABLE IF NOT EXISTS lines (
                id INTEGER PRIMARY KEY, txn INTEGER NOT NULL REFERENCES transactions(id),
                sku TEXT NOT NULL REFERENCES products(sku), quantity INTEGER NOT NULL CHECK(quantity > 0),
                unit_price INTEGER NOT NULL CHECK(unit_price >= 0));
            CREATE INDEX IF NOT EXISTS ix_lines_sku ON lines(sku, id);
            """);
    }

    // run SQL and return the rows
    public List<string[]> Query(string sql)
    {
        List<string[]> rows = [];
        // SQLite calls this for every row
        RowCallback callback = (_, count, values, _) =>
        {
            var row = new string[count];
            for (int i = 0; i < count; i++)
                row[i] = Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(values, i * IntPtr.Size)) ?? "";
            rows.Add(row);
            return 0;
        };
        var status = Exec(handle, sql, callback, IntPtr.Zero, out var error);
        if (status == 0) return rows;
        var message = Marshal.PtrToStringUTF8(error) ?? "SQLite operation failed.";
        Free(error);
        throw new InvalidOperationException(message);
    }

    // if there is an error, undo everything
    public T Transaction<T>(Func<T> action)
    {
        Query("BEGIN IMMEDIATE");
        try
        {
            var result = action();
            Query("COMMIT");
            return result;
        }
        catch
        {
            Query("ROLLBACK");
            throw;
        }
    }

    // make the text safe in SQL
    public static string Literal(string value) =>
        "CAST(X'" + Convert.ToHexString(System.Text.Encoding.UTF8.GetBytes(value)) + "' AS TEXT)";
    public static long Number(string value) => long.Parse(value, CultureInfo.InvariantCulture);
    // close the database
    public void Dispose()
    {
        if (handle == IntPtr.Zero) return;
        Close(handle);
        handle = IntPtr.Zero;
    }

    // SQLite functions from Windows
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int RowCallback(IntPtr context, int count, IntPtr values, IntPtr names);
    [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_open_v2", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out IntPtr db, int flags, IntPtr vfs);
    [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_exec", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Exec(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, RowCallback callback, IntPtr context, out IntPtr error);
    [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_free", CallingConvention = CallingConvention.Cdecl)]
    private static extern void Free(IntPtr error);
    [DllImport("winsqlite3.dll", EntryPoint = "sqlite3_close", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Close(IntPtr db);
}
