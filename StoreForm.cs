namespace SupermarketManagement;

internal sealed class StoreForm : Form
{
    private readonly Database db;
    private readonly Catalog catalog;
    private readonly InventoryTransactions transactions;
    private readonly PurchaseReceivingFacade receiving;
    private readonly IProductPricing pricing;
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly ComboBox roles = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
    private readonly ToolStripStatusLabel status = new("Ready");

    public StoreForm(Database database)
    {
        db = database;
        catalog = new(db);
        transactions = new(db);
        receiving = new(transactions);
        pricing = new PriceAuthorizationProxy(new ProductPricingService(db),
            () => roles.SelectedIndex == 1 ? StoreRole.Manager : StoreRole.Clerk);

        Text = "Supermarket Management System";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new(1080, 700);
        MinimumSize = new(860, 550);
        Font = new Font("Segoe UI", 10);
        var header = Bar();
        header.Dock = DockStyle.Top;
        roles.Items.AddRange(["Clerk", "Manager"]);
        roles.SelectedIndex = 0;
        header.Controls.AddRange([Label("Demo role"), roles]);
        var bottom = new StatusStrip();
        bottom.Items.Add(status);
        Controls.Add(tabs);
        Controls.Add(header);
        Controls.Add(bottom);

        Products();
        Suppliers();
        Order(false);
        Order(true);
        Stock();
        Import();
    }

    private void Products()
    {
        var tab = Page("Products");
        var grid = Grid("SKU", "Name", "Price (EGP)", "In stock", "Reorder at");
        var sku = Input();
        var name = Input(160);
        var price = Amount();
        var threshold = Amount(0);
        var search = Input(160);
        void Refresh() => FillGrid(grid, catalog.Products()
            .Where(row => row[0].Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)
                || row[1].Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(row => new[] { row[0], row[1], Money.Display(Database.Number(row[2])), row[3], row[4] }));
        var fields = Bar(Label("SKU"), sku, Label("Name"), name, Label("Price"), price,
            Label("Reorder at"), threshold);
        var actions = Bar(Button("Add product", () =>
        {
            catalog.Add(new(sku.Text, name.Text, price.Value, (int)threshold.Value));
            Refresh();
            status.Text = "Product added.";
        }), Button("Change selected price", () =>
        {
            pricing.Change(Selected(grid), price.Value);
            Refresh();
            status.Text = "Price changed.";
        }), Label("Search"), search, Button("Refresh", Refresh));
        search.TextChanged += (_, _) => Run(Refresh);
        tab.Enter += (_, _) => Run(Refresh);
        Place(tab, grid, fields, actions);
        Refresh();
    }

    private void Suppliers()
    {
        var tab = Page("Suppliers");
        var grid = Grid("ID", "Supplier", "Contact");
        var name = Input(180);
        var contact = Input(180);
        void Refresh() => FillGrid(grid, db.Query("SELECT id,name,contact FROM suppliers ORDER BY name"));
        Place(tab, grid, Bar(Label("Name"), name, Label("Contact"), contact, Button("Add supplier", () =>
        {
            if (string.IsNullOrWhiteSpace(name.Text)) throw new InvalidOperationException("Enter a supplier name.");
            db.Query($"INSERT INTO suppliers(name,contact) VALUES({Database.Literal(name.Text.Trim())},{Database.Literal(contact.Text.Trim())})");
            name.Clear();
            contact.Clear();
            Refresh();
        })));
        tab.Enter += (_, _) => Run(Refresh);
        Refresh();
    }

    private record Choice(string Key, string Name)
    {
        public override string ToString() => Name;
    }

    private void Order(bool sale)
    {
        var tab = Page(sale ? "Sales" : "Purchases");
        var cart = Grid("SKU", "Quantity", "Unit price (EGP)");
        var records = Grid("ID", "Recorded (UTC)", "Total (EGP)", "Supplier");
        var history = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
        history.Panel1.Controls.Add(cart);
        history.Panel2.Controls.Add(records);
        history.Panel2.Controls.Add(new Label { Text = "Recorded transactions", Dock = DockStyle.Top, Height = 26 });
        List<Entry> entries = [];
        var products = Choices();
        var supplier = Choices();
        var quantity = Amount(0, 1);
        var cost = Amount();
        var discount = Amount(2, 0, 100);
        var total = Label("Total: 0.00 EGP");
        ISalePricingStrategy Strategy() => sale && discount.Value > 0
            ? new PercentageDiscountPricing(discount.Value) : new StandardPricing();
        void DrawCart()
        {
            FillGrid(cart, entries.Select(e => new[] { e.Sku, e.Quantity.ToString(), Money.Display(e.UnitPrice) }));
            total.Text = $"Total: {Money.Display(Strategy().Calculate(entries.Sum(e => e.Quantity * e.UnitPrice)))} EGP";
        }
        void Refresh()
        {
            Populate(products, catalog.Products().Select(p => new Choice(p[0], $"{p[0]} | {p[1]}")));
            if (!sale) Populate(supplier, db.Query("SELECT id,name FROM suppliers ORDER BY name")
                .Select(s => new Choice(s[0], s[1])));
            var kind = Database.Literal(sale ? "Sale" : "Purchase");
            FillGrid(records, db.Query($"SELECT t.id,t.created,t.total,COALESCE(s.name,'') FROM transactions t LEFT JOIN suppliers s ON s.id=t.supplier WHERE t.kind={kind} ORDER BY t.id DESC")
                .Select(r => new[] { r[0], r[1], Money.Display(Database.Number(r[2])), r[3] }));
        }
        var fields = Bar(Label("Product"), products, Label("Quantity"), quantity);
        if (!sale) fields.Controls.AddRange([Label("Unit cost"), cost, Label("Supplier"), supplier]);
        else fields.Controls.AddRange([Label("Discount %"), discount]);
        discount.ValueChanged += (_, _) => Run(DrawCart);
        var actions = Bar(Button("Add line", () =>
        {
            var product = Pick(products);
            var row = catalog.Products().First(p => p[0] == product);
            entries.Add(new(product, (int)quantity.Value, sale ? Database.Number(row[2]) : Money.Cents(cost.Value)));
            DrawCart();
        }), Button("Remove selected line", () =>
        {
            if (cart.CurrentRow is null) return;
            entries.RemoveAt(cart.CurrentRow.Index);
            DrawCart();
        }), Button(sale ? "Confirm sale" : "Receive purchase", () =>
        {
            var id = sale ? transactions.Save("Sale", null, entries, Strategy())
                : receiving.ReceivePurchase(Database.Number(Pick(supplier)), entries);
            entries.Clear();
            DrawCart();
            Refresh();
            status.Text = $"Transaction #{id} recorded.";
        }), total);
        Place(tab, history, fields, actions);
        tab.Enter += (_, _) => Run(Refresh);
        Refresh();
    }

    private void Stock()
    {
        var tab = Page("Stock history");
        var grid = Grid("Recorded", "Movement", "Quantity", "Transaction");
        var low = Grid("SKU", "Product", "In stock", "Reorder at");
        var products = Choices();
        var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal };
        split.Panel1.Controls.Add(low);
        split.Panel1.Controls.Add(new Label { Text = "Low stock", Dock = DockStyle.Top, Height = 26 });
        split.Panel2.Controls.Add(grid);
        void History() => FillGrid(grid, products.SelectedItem is Choice c ? new MovementHistory(db, c.Key) : []);
        void Refresh()
        {
            var rows = catalog.Products();
            Populate(products, rows.Select(p => new Choice(p[0], $"{p[0]} | {p[1]}")));
            FillGrid(low, rows.Where(p => Database.Number(p[3]) <= Database.Number(p[4]))
                .Select(p => new[] { p[0], p[1], p[3], p[4] }));
            History();
        }
        products.SelectedIndexChanged += (_, _) => Run(History);
        Place(tab, split, Bar(Label("Product history"), products, Button("Refresh", Refresh)));
        tab.Enter += (_, _) => Run(Refresh);
        Refresh();
    }

    private void Import()
    {
        var tab = Page("CSV import");
        var grid = Grid("Row", "Result");
        Place(tab, grid, Bar(Button("Choose and import CSV", () =>
        {
            using var picker = new OpenFileDialog { Filter = "CSV files (*.csv)|*.csv" };
            if (picker.ShowDialog(this) != DialogResult.OK) return;
            IProductImportSource source = new CsvProductImportAdapter(picker.FileName);
            grid.Rows.Clear();
            foreach (var row in source.Read())
            {
                var result = row.Error;
                if (row.Product is ProductDraft product)
                {
                    try { catalog.Add(product); result = $"Imported {product.Sku}"; }
                    catch (InvalidOperationException ex) { result = ex.Message; }
                }
                grid.Rows.Add(row.Line, result ?? "Invalid row.");
            }
        }), Label("Columns: sku,name,price,threshold")));
    }

    private void Run(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or OverflowException)
        { MessageBox.Show(this, ex.Message, "Supermarket", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private static void Place(TabPage tab, Control content, params FlowLayoutPanel[] bars)
    {
        tab.Controls.Add(content);
        foreach (var bar in bars.Reverse())
        {
            bar.Dock = DockStyle.Top;
            tab.Controls.Add(bar);
        }
    }

    private TabPage Page(string title)
    {
        var tab = new TabPage(title) { Padding = new Padding(10) };
        tabs.TabPages.Add(tab);
        return tab;
    }

    private Button Button(string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += (_, _) => Run(action);
        return button;
    }

    private static Label Label(string text) => new() { Text = text, AutoSize = true, Margin = new Padding(6, 7, 4, 0) };
    private static TextBox Input(int width = 95) => new() { Width = width };
    private static NumericUpDown Amount(int decimals = 2, int min = 0, int max = 1_000_000) =>
        new() { DecimalPlaces = decimals, Minimum = min, Maximum = max, Value = min, Width = 100 };
    private static ComboBox Choices() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };

    private static void Populate(ComboBox list, IEnumerable<Choice> choices)
    {
        var prior = (list.SelectedItem as Choice)?.Key;
        var items = choices.ToArray();
        list.Items.Clear();
        list.Items.AddRange(items);
        if (items.Length > 0) list.SelectedIndex = Math.Max(0, Array.FindIndex(items, item => item.Key == prior));
    }

    private static string Pick(ComboBox list) => (list.SelectedItem as Choice)?.Key
        ?? throw new InvalidOperationException("Select an item first.");

    private static string Selected(DataGridView grid) => grid.CurrentRow?.Cells[0].Value?.ToString()
        ?? throw new InvalidOperationException("Select a product first.");

    private static FlowLayoutPanel Bar(params Control[] controls)
    {
        var bar = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Padding = new Padding(5) };
        bar.Controls.AddRange(controls);
        return bar;
    }

    private static DataGridView Grid(params string[] columns)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false
        };
        foreach (var column in columns)
        {
            var index = grid.Columns.Add(column, column);
            grid.Columns[index].SortMode = DataGridViewColumnSortMode.NotSortable;
        }
        return grid;
    }

    private static void FillGrid(DataGridView grid, IEnumerable<string[]> rows)
    {
        grid.Rows.Clear();
        foreach (var row in rows) grid.Rows.Add(row.Cast<object>().ToArray());
    }
}
