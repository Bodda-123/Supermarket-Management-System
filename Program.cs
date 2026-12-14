namespace SupermarketManagement;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            var directory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SupermarketManagement");
            Directory.CreateDirectory(directory);
            using var db = new Database(Path.Combine(directory, "store-factory.sqlite3"));
            Application.Run(new StoreForm(db));
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(ex.Message, "Supermarket Management System", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
