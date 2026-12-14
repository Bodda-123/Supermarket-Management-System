namespace SupermarketManagement;

// main form, has all the screens
internal sealed class StoreForm : Form
{
    private readonly Database db;
    private readonly Catalog catalog;
    private readonly InventoryTransactions transactions;
    private readonly PurchaseReceivingFacade receiving;
    // colors
    private static readonly Color Ink = Color.FromArgb(22, 46, 40);
    private static readonly Color Forest = Color.FromArgb(18, 49, 39);
    private static readonly Color Green = Color.FromArgb(19, 111, 78);
    private static readonly Color Canvas = Color.FromArgb(241, 246, 243);
    private static readonly Color Line = Color.FromArgb(218, 231, 224);
    private readonly Panel workspace = new() { Dock = DockStyle.Fill };
    private readonly Panel sidebar = new() { Dock = DockStyle.Left, Width = 182, BackColor = Forest };
    private readonly Label pageTitle = new() { AutoSize = true, ForeColor = Ink, Font = new Font("Segoe UI", 20, FontStyle.Bold) };
    private readonly Dictionary<Panel, Action> refreshPage = [];
    private Panel? activePage;
    private Button? activeLink;
    private readonly ToolStripStatusLabel status = new("Ready");

    public StoreForm(Database database)
    {
        db = database;
        catalog = new(db);
        transactions = new(db);
        receiving = new(transactions);

        Text = "Supermarket Management System";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new(1240, 780);
        MinimumSize = new(960, 620);
        Font = new Font("Segoe UI", 10);
        BackColor = Canvas;
        ForeColor = Ink;

        // top bar
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top, Height = 76, BackColor = Color.White,
            ColumnCount = 2, RowCount = 1, Padding = new Padding(22, 0, 16, 0)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        pageTitle.Anchor = AnchorStyles.Left;
        header.Controls.Add(pageTitle, 0, 0);
        sidebar.Controls.Add(new Label
        {
            Text = "Supermarket", Dock = DockStyle.Top, Height = 76,
            ForeColor = Color.White, Font = new Font("Segoe UI", 14, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 0, 0)
        });
        // status bar
        var bottom = new StatusStrip { BackColor = Color.White, SizingGrip = false };
        bottom.Items.Add(status);
        var main = new Panel { Dock = DockStyle.Fill, BackColor = Canvas };
        main.Controls.Add(workspace);
        main.Controls.Add(header);
        Controls.Add(main);
        Controls.Add(sidebar);
        Controls.Add(bottom);

        // create the screens
        Products();
        Suppliers();
        Order(false);
        Order(true);
        Stock();
        Import();
    }

    // products screen
    private void Products()
    {
        var tab = Page("Products");
        var grid = Grid("SKU", "Name", "Type", "Price (EGP)", "In stock", "Reorder at");
        var sku = Input();
        var name = Input(160);
        var price = Amount();
        var threshold = Amount(0);
        var type = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
        type.Items.AddRange([ProductType.Piece, ProductType.Weight]);
        type.SelectedIndex = 0;
        var search = Input(160);
        // show the products that match the search
        void Refresh() => FillGrid(grid, catalog.Products()
            .Where(row => row[0].Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)
                || row[1].Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(row =>
            {
                var product = FromRow(row);
                return new[] { row[0], row[1], row[5], product.ShowPrice(), product.ShowQuantity(row[3]), product.ShowQuantity(row[4]) };
            }));
        var fields = Bar(Label("SKU"), sku, Label("Name"), name, Label("Price"), price,
            Label("Reorder at"), threshold, Label("Type"), type);
        var actions = Bar(Button("Add product", () =>
        {
            catalog.Add(new(sku.Text, name.Text, price.Value, (int)threshold.Value, (ProductType)type.SelectedItem!));
            Refresh();
            status.Text = "Product added.";
        }), Button("Change selected price", () =>
        {
            catalog.ChangePrice(Selected(grid), price.Value);
            Refresh();
            status.Text = "Price changed.";
        }), Label("Search"), search, Button("Refresh", Refresh));
        search.TextChanged += (_, _) => Run(Refresh);
        refreshPage[tab] = Refresh;
        Place(tab, grid, fields, actions);
        Refresh();
    }

    // create the product using the factory
    private static Product FromRow(string[] row) =>
        ProductFactory.CreateProduct(Enum.Parse<ProductType>(row[5]), row[1], Database.Number(row[2]));

    // suppliers screen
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
        refreshPage[tab] = Refresh;
        Refresh();
    }

    // item in a combo box
    private record Choice(string Key, string Name)
    {
        public override string ToString() => Name;
    }

    // sales and purchases screen, sale = true for sales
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
        // choose the pricing strategy
        ISalePricingStrategy Strategy() => sale && discount.Value > 0
            ? new PercentageDiscountPricing(discount.Value) : new StandardPricing();
        // show the lines and the total
        void DrawCart()
        {
            FillGrid(cart, entries.Select(e => new[] { e.Sku, e.Product.ShowQuantity(e.Quantity.ToString()), e.Product.ShowPrice() }));
            total.Text = $"Total: {Money.Display(Strategy().Calculate(entries.Sum(e => e.Total)))} EGP";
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
        var fields = Bar(Label("Product"), products, Label("Quantity (pcs or g)"), quantity);
        if (!sale) fields.Controls.AddRange([Label("Unit cost"), cost, Label("Supplier"), supplier]);
        else fields.Controls.AddRange([Label("Discount %"), discount]);
        discount.ValueChanged += (_, _) => Run(DrawCart);
        var actions = Bar(Button("Add line", () =>
        {
            var product = Pick(products);
            var row = catalog.Products().First(p => p[0] == product);
            entries.Add(new(product, (int)quantity.Value, sale ? Database.Number(row[2]) : Money.Cents(cost.Value), Enum.Parse<ProductType>(row[5])));
            DrawCart();
        }), Button("Remove selected line", () =>
        {
            if (cart.CurrentRow is null) return;
            entries.RemoveAt(cart.CurrentRow.Index);
            DrawCart();
        }), Button(sale ? "Confirm sale" : "Receive purchase", () =>
        {
            // save the sale, or receive the purchase using the facade
            var id = sale ? transactions.Save("Sale", null, entries, Strategy())
                : receiving.ReceivePurchase(Database.Number(Pick(supplier)), entries);
            entries.Clear();
            DrawCart();
            Refresh();
            status.Text = $"Transaction #{id} recorded.";
        }), total);
        Place(tab, history, fields, actions);
        refreshPage[tab] = Refresh;
        Refresh();
    }

    // stock history screen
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
        // show the movements using the iterator
        void History() => FillGrid(grid, products.SelectedItem is Choice c ? new MovementHistory(db, c.Key) : []);
        void Refresh()
        {
            var rows = catalog.Products();
            Populate(products, rows.Select(p => new Choice(p[0], $"{p[0]} | {p[1]}")));
            // products that need reorder
            FillGrid(low, rows.Where(p => Database.Number(p[3]) <= Database.Number(p[4]))
                .Select(p => new[] { p[0], p[1], FromRow(p).ShowQuantity(p[3]), FromRow(p).ShowQuantity(p[4]) }));
            History();
        }
        products.SelectedIndexChanged += (_, _) => Run(History);
        Place(tab, split, Bar(Label("Product history"), products, Button("Refresh", Refresh)));
        refreshPage[tab] = Refresh;
        Refresh();
    }

    // CSV import screen
    private void Import()
    {
        var tab = Page("CSV import");
        var grid = Grid("Row", "Result");
        Place(tab, grid, Bar(Button("Choose and import CSV", () =>
        {
            using var picker = new OpenFileDialog { Filter = "CSV files (*.csv)|*.csv" };
            if (picker.ShowDialog(this) != DialogResult.OK) return;
            // read the file using the adapter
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

    // run the action and show a message if there is an error
    private void Run(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException or OverflowException)
        { MessageBox.Show(this, ex.Message, "Supermarket", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    // add the controls to the screen
    private static void Place(Panel tab, Control content, params FlowLayoutPanel[] bars)
    {
        tab.Controls.Add(content);
        foreach (var bar in bars.Reverse())
        {
            bar.Dock = DockStyle.Top;
            tab.Controls.Add(bar);
        }
    }

    // make a new screen and its button in the sidebar
    private Panel Page(string title)
    {
        var page = new Panel { Dock = DockStyle.Fill, BackColor = Canvas, Padding = new Padding(18), Visible = false };
        workspace.Controls.Add(page);
        var link = new Button
        {
            Text = title, Dock = DockStyle.Top, Height = 46, FlatStyle = FlatStyle.Flat,
            BackColor = Forest, ForeColor = Color.White, UseVisualStyleBackColor = false,
            TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(16, 0, 0, 0),
            Cursor = Cursors.Hand
        };
        link.FlatAppearance.BorderSize = 0;
        link.FlatAppearance.MouseOverBackColor = Color.FromArgb(28, 72, 55);
        sidebar.Controls.Add(link);
        link.SendToBack();
        link.Click += (_, _) => ShowPage(title, page, link);
        if (activePage is null) ShowPage(title, page, link);
        return page;
    }

    // open a screen and hide the old one
    private void ShowPage(string title, Panel page, Button link)
    {
        activePage?.Hide();
        if (activeLink is not null) activeLink.BackColor = Forest;
        activePage = page;
        activeLink = link;
        pageTitle.Text = title;
        link.BackColor = Green;
        page.Show();
        if (refreshPage.TryGetValue(page, out var refresh)) Run(refresh);
    }

    // small methods to make the controls
    private Button Button(string text, Action action)
    {
        var secondary = text is "Refresh" or "Remove selected line" or "Change selected price";
        var button = new Button
        {
            Text = text, AutoSize = true, MinimumSize = new Size(0, 34),
            Padding = new Padding(10, 0, 10, 0), FlatStyle = FlatStyle.Flat,
            BackColor = secondary ? Color.White : Green, ForeColor = secondary ? Ink : Color.White,
            UseVisualStyleBackColor = false, Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderColor = secondary ? Line : Green;
        button.Click += (_, _) => Run(action);
        return button;
    }

    private static Label Label(string text) => new() { Text = text, AutoSize = true, ForeColor = Ink, Margin = new Padding(8, 8, 4, 0) };
    private static TextBox Input(int width = 95) => new() { Width = width };
    private static NumericUpDown Amount(int decimals = 2, int min = 0, int max = 1_000_000) =>
        new() { DecimalPlaces = decimals, Minimum = min, Maximum = max, Value = min, Width = 100 };
    private static ComboBox Choices() => new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 170 };

    // fill the combo box and keep the old selection
    private static void Populate(ComboBox list, IEnumerable<Choice> choices)
    {
        var prior = (list.SelectedItem as Choice)?.Key;
        var items = choices.ToArray();
        list.Items.Clear();
        list.Items.AddRange(items);
        if (items.Length > 0) list.SelectedIndex = Math.Max(0, Array.FindIndex(items, item => item.Key == prior));
    }

    // get the selected item
    private static string Pick(ComboBox list) => (list.SelectedItem as Choice)?.Key
        ?? throw new InvalidOperationException("Select an item first.");

    // get the selected row
    private static string Selected(DataGridView grid) => grid.CurrentRow?.Cells[0].Value?.ToString()
        ?? throw new InvalidOperationException("Select a product first.");

    private static FlowLayoutPanel Bar(params Control[] controls)
    {
        var bar = new FlowLayoutPanel { AutoSize = true, WrapContents = true, Padding = new Padding(8), BackColor = Color.White };
        bar.Controls.AddRange(controls);
        return bar;
    }

    // make a table with these columns
    private static DataGridView Grid(params string[] columns)
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
            RowHeadersVisible = false, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
            BackgroundColor = Color.White, BorderStyle = BorderStyle.FixedSingle, GridColor = Line,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            EnableHeadersVisualStyles = false, ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeight = 42, RowTemplate = { Height = 38 },
            DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White, ForeColor = Ink, SelectionBackColor = Color.FromArgb(209, 235, 222),
                SelectionForeColor = Ink, Padding = new Padding(8, 0, 8, 0)
            },
            AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(248, 251, 249) },
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Forest, ForeColor = Color.White, SelectionBackColor = Forest,
                Padding = new Padding(8, 0, 8, 0)
            }
        };
        foreach (var column in columns)
        {
            var index = grid.Columns.Add(column, column);
            grid.Columns[index].SortMode = DataGridViewColumnSortMode.NotSortable;
        }
        return grid;
    }

    // clear the table and add the new rows
    private static void FillGrid(DataGridView grid, IEnumerable<string[]> rows)
    {
        grid.Rows.Clear();
        foreach (var row in rows) grid.Rows.Add(row.Cast<object>().ToArray());
    }
}
