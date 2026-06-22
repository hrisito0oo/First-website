using DiscoControlCentre.Helpers;
using DiscoControlCentre.Models;
using DiscoControlCentre.Services;

namespace DiscoControlCentre.Forms;

public class ZonesForm : Form
{
    // ── Controls ─────────────────────────────────────────────────────────────
    private DataGridView _grid      = null!;
    private TextBox      _txtName   = null!;
    private TextBox      _txtCap    = null!;
    private Button       _btnAdd    = null!;
    private Button       _btnDelete = null!;
    private Button       _btnBFS    = null!;
    private Button       _btnDFS    = null!;
    private Button       _btnSort   = null!;
    private Button       _btnDrink  = null!;
    private Button       _btnMoney  = null!;
    private Button       _btnVIP    = null!;
    private ListBox      _logBox    = null!;
    private Label        _lblStatus = null!;
    private Label        _lblRev    = null!;
    private PictureBox   _pbFx      = null!;
    private ComboBox     _cmbFrom   = null!;
    private ComboBox     _cmbTo     = null!;
    private TextBox      _txtW      = null!;
    private Button       _btnEdge   = null!;
    private ListBox      _lbDS      = null!;
    private System.Windows.Forms.Timer _timer = null!;

    // ── Particle state ────────────────────────────────────────────────────────
    private readonly List<(float x, float y, float vy, float alpha, string sym)> _coins  = new();
    private readonly List<(float x, float y, float vy, float r, Color c)>        _bubbles = new();
    private bool  _flash; Color _flashC; int _flashTick;
    private float _revenue;
    private readonly Random _rng = new();

    public ZonesForm()
    {
        ThemeHelper.ApplyDarkForm(this);
        Text = "Zones & Graph Manager";
        Size = new Size(1000, 740);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
        RefreshGrid();
        RefreshEdgeCombos();
        RefreshDS();
        ServiceLocator.Graph.ZonesChanged += () =>
        {
            if (IsDisposed) return;
            Invoke(() => { RefreshGrid(); RefreshEdgeCombos(); RefreshDS(); });
        };
        _timer = new System.Windows.Forms.Timer { Interval = 28 };
        _timer.Tick += Tick;
        _timer.Start();
    }

    // ── Layout ────────────────────────────────────────────────────────────────
    private void BuildUI()
    {
        // Title
        var title = ThemeHelper.MakeLabel("ZONES & GRAPH MANAGER", 17f, FontStyle.Bold, ThemeHelper.Cyan);
        title.Bounds = new Rectangle(18, 10, 680, 32);

        _lblStatus = ThemeHelper.MakeLabel("Ready", 9.5f, FontStyle.Bold, ThemeHelper.Green);
        _lblStatus.Bounds    = new Rectangle(660, 14, 320, 22);
        _lblStatus.TextAlign = ContentAlignment.MiddleRight;
        _lblStatus.AutoSize  = false;

        // DataGridView
        _grid = new DataGridView
        {
            Bounds                   = new Rectangle(18, 50, 640, 260),
            BackgroundColor          = ThemeHelper.CardBg,
            GridColor                = ThemeHelper.PanelBg,
            BorderStyle              = BorderStyle.None,
            RowHeadersVisible        = false,
            AllowUserToAddRows       = false,
            AllowUserToDeleteRows    = false,
            ReadOnly                 = true,
            SelectionMode            = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode      = DataGridViewAutoSizeColumnsMode.Fill,
            EnableHeadersVisualStyles = false,
            DefaultCellStyle         = { BackColor = ThemeHelper.CardBg, ForeColor = ThemeHelper.TextHi, SelectionBackColor = ThemeHelper.Purple, SelectionForeColor = Color.White },
            ColumnHeadersDefaultCellStyle = { BackColor = ThemeHelper.PanelBg, ForeColor = ThemeHelper.Cyan, Font = new Font("Segoe UI", 9f, FontStyle.Bold) }
        };
        foreach (var c in new[] { "ID","Zone Name","Capacity","Crowd","Density","Energy","Status" })
            _grid.Columns.Add(c, c);
        _grid.Columns[0].FillWeight = 5;
        _grid.Columns[4].FillWeight = 10;

        // Right panel – live data structures
        var grpDS = GB("DATA STRUCTURES (LIVE)", 668, 50, 314, 260);
        _lbDS = ThemeHelper.MakeListBox();
        _lbDS.Bounds = new Rectangle(5, 18, 302, 236);
        grpDS.Controls.Add(_lbDS);

        // Add Zone group
        var grpAdd = GB("ADD ZONE", 18, 320, 300, 100);
        var lN = ThemeHelper.MakeLabel("Name:", 9f, color: ThemeHelper.TextLo); lN.Location = new Point(8, 26);
        _txtName = Txt("e.g. Chill Room"); _txtName.Bounds = new Rectangle(64, 22, 224, 24);
        var lC = ThemeHelper.MakeLabel("Cap:", 9f, color: ThemeHelper.TextLo); lC.Location = new Point(8, 58);
        _txtCap = Txt("100"); _txtCap.Bounds = new Rectangle(64, 54, 90, 24);
        _btnAdd = ThemeHelper.MakeButton("ADD", ThemeHelper.Green, 90, 24); _btnAdd.Location = new Point(162, 54);
        grpAdd.Controls.AddRange(new Control[] { lN, _txtName, lC, _txtCap, _btnAdd });

        // Edge group
        var grpE = GB("ADD CONNECTION", 328, 320, 322, 100);
        var lF = ThemeHelper.MakeLabel("From:", 9f, color: ThemeHelper.TextLo); lF.Location = new Point(6, 26);
        _cmbFrom = Cmb(); _cmbFrom.Bounds = new Rectangle(48, 22, 110, 24);
        var lT = ThemeHelper.MakeLabel("To:", 9f, color: ThemeHelper.TextLo); lT.Location = new Point(170, 26);
        _cmbTo = Cmb(); _cmbTo.Bounds = new Rectangle(192, 22, 120, 24);
        var lW = ThemeHelper.MakeLabel("Wt:", 9f, color: ThemeHelper.TextLo); lW.Location = new Point(6, 58);
        _txtW = Txt("1.0"); _txtW.Bounds = new Rectangle(36, 54, 60, 24);
        _btnEdge = ThemeHelper.MakeButton("CONNECT", Color.FromArgb(0,140,200), 110, 24); _btnEdge.Location = new Point(106, 54);
        grpE.Controls.AddRange(new Control[] { lF, _cmbFrom, lT, _cmbTo, lW, _txtW, _btnEdge });

        // Algorithm action buttons
        _btnDelete = ThemeHelper.MakeButton("DELETE ZONE", Color.FromArgb(180,30,30), 148, 36); _btnDelete.Bounds = new Rectangle(18, 432, 148, 36);
        _btnBFS    = ThemeHelper.MakeButton("RUN BFS ▶",   ThemeHelper.Purple,        130, 36); _btnBFS.Bounds    = new Rectangle(174, 432, 130, 36);
        _btnDFS    = ThemeHelper.MakeButton("RUN DFS ▶",   Color.FromArgb(140,60,0),  130, 36); _btnDFS.Bounds    = new Rectangle(312, 432, 130, 36);
        _btnSort   = ThemeHelper.MakeButton("SORT DENSITY",Color.FromArgb(0,110,90),  140, 36); _btnSort.Bounds   = new Rectangle(450, 432, 140, 36);

        // ── CLUB ACTION BUTTONS ───────────────────────────────────────────────
        var sepA = new Panel { BackColor = ThemeHelper.Gold, Bounds = new Rectangle(18, 480, 964, 1) };
        var lblA = ThemeHelper.MakeLabel("⚡  CLUB ACTIONS", 10f, FontStyle.Bold, ThemeHelper.Gold);
        lblA.Bounds = new Rectangle(18, 488, 220, 20);

        _btnDrink = ThemeHelper.MakeButton("🍹 ORDER DRINKS",       Color.FromArgb(160, 80,  0),  170, 50);
        _btnDrink.Bounds = new Rectangle(18,  512, 170, 50);
        _btnDrink.Font   = new Font("Segoe UI", 10f, FontStyle.Bold);

        _btnMoney = ThemeHelper.MakeButton("💵 MONEY TRANSFER",     Color.FromArgb(0,  130, 55),  170, 50);
        _btnMoney.Bounds = new Rectangle(200, 512, 170, 50);
        _btnMoney.Font   = new Font("Segoe UI", 10f, FontStyle.Bold);

        _btnVIP   = ThemeHelper.MakeButton("👑 VIP TABLE UPGRADE",  Color.FromArgb(130, 40, 180), 170, 50);
        _btnVIP.Bounds   = new Rectangle(382, 512, 170, 50);
        _btnVIP.Font     = new Font("Segoe UI", 10f, FontStyle.Bold);

        var lblRevLbl = ThemeHelper.MakeLabel("REVENUE:", 9.5f, FontStyle.Bold, ThemeHelper.TextLo);
        lblRevLbl.Bounds = new Rectangle(580, 516, 90, 20);
        _lblRev = ThemeHelper.MakeLabel("£ 0.00", 18f, FontStyle.Bold, ThemeHelper.Gold);
        _lblRev.Bounds   = new Rectangle(580, 536, 220, 28);

        // Log
        var sep2 = new Panel { BackColor = ThemeHelper.Purple, Bounds = new Rectangle(18, 573, 964, 1) };
        var lblLog = ThemeHelper.MakeLabel("ALGORITHM LOG", 9f, FontStyle.Bold, ThemeHelper.TextLo);
        lblLog.Bounds = new Rectangle(18, 580, 200, 20);
        _logBox = ThemeHelper.MakeListBox();
        _logBox.Bounds = new Rectangle(18, 602, 964, 120);
        _logBox.HorizontalScrollbar = true;

        // Effect overlay (transparent, on top)
        _pbFx = new PictureBox { Bounds = new Rectangle(0,0,1000,740), BackColor = Color.Transparent };
        _pbFx.Paint += PaintFx;

        Controls.AddRange(new Control[] {
            title, _lblStatus,
            _grid, grpDS, grpAdd, grpE,
            _btnDelete, _btnBFS, _btnDFS, _btnSort,
            sepA, lblA,
            _btnDrink, _btnMoney, _btnVIP, lblRevLbl, _lblRev,
            sep2, lblLog, _logBox,
            _pbFx
        });

        _btnAdd.Click    += OnAdd;
        _btnDelete.Click += OnDelete;
        _btnBFS.Click    += OnBFS;
        _btnDFS.Click    += OnDFS;
        _btnSort.Click   += OnSort;
        _btnEdge.Click   += OnAddEdge;
        _btnDrink.Click  += OnDrinks;
        _btnMoney.Click  += OnMoneyTransfer;
        _btnVIP.Click    += OnVIPUpgrade;

        _pbFx.BringToFront();
    }

    // ── Timer ─────────────────────────────────────────────────────────────────
    private void Tick(object? s, EventArgs e)
    {
        for (int i = _coins.Count - 1; i >= 0; i--)
        {
            var p = _coins[i];
            _coins[i] = (p.x, p.y + p.vy, p.vy, p.alpha - 0.014f, p.sym);
            if (_coins[i].alpha <= 0 || _coins[i].y > Height) _coins.RemoveAt(i);
        }
        for (int i = _bubbles.Count - 1; i >= 0; i--)
        {
            var b = _bubbles[i];
            _bubbles[i] = (b.x, b.y - b.vy, b.vy, b.r, b.c);
            if (_bubbles[i].y < -20) _bubbles.RemoveAt(i);
        }
        if (_flash && --_flashTick <= 0) _flash = false;
        _pbFx.Invalidate();
    }

    private void PaintFx(object? s, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        if (_flash)
        {
            int a = (int)(_flashTick / 12f * 110);
            g.FillRectangle(new SolidBrush(Color.FromArgb(a, _flashC)), ClientRectangle);
        }

        using var font = new Font("Segoe UI", 16f, FontStyle.Bold);
        foreach (var (x, y, _, alpha, sym) in _coins)
        {
            int a = (int)(alpha * 255);
            if (a < 5) continue;
            g.DrawString(sym, font, new SolidBrush(Color.FromArgb(a, ThemeHelper.Gold)), x, y);
        }

        foreach (var (x, y, _, r, c) in _bubbles)
        {
            g.FillEllipse(new SolidBrush(Color.FromArgb(100, c)), x, y, r, r);
            g.DrawEllipse(new Pen(Color.FromArgb(200, c), 1.5f), x, y, r, r);
        }
    }

    // ── Algorithm buttons ─────────────────────────────────────────────────────
    private void OnAdd(object? s, EventArgs e)
    {
        var (ok1, err1) = AlgorithmService.ValidateZoneName(_txtName.Text);
        var (ok2, err2) = AlgorithmService.ValidateNumeric(_txtCap.Text, 1, 9999);
        if (!ok1) { Status(err1, ThemeHelper.Pink); SoundService.PlayAlertTone(); return; }
        if (!ok2) { Status(err2, ThemeHelper.Pink); SoundService.PlayAlertTone(); return; }
        var z = ServiceLocator.Graph.AddZone(_txtName.Text.Trim(), int.Parse(_txtCap.Text.Trim()));
        Log($"+ Zone '{z.Name}' added (cap {z.Capacity}) → ID {z.Id}");
        Status($"Zone '{z.Name}' created!", ThemeHelper.Green);
        Flash(ThemeHelper.Green); SoundService.PlayVIPSound();
    }

    private void OnDelete(object? s, EventArgs e)
    {
        if (_grid.SelectedRows.Count == 0) { Status("Select a row first.", ThemeHelper.Pink); return; }
        int id = (int)_grid.SelectedRows[0].Cells[0].Value;
        var z  = ServiceLocator.Graph.Graph.GetZone(id);
        if (z is null) return;
        if (MessageBox.Show($"Delete '{z.Name}'?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        ServiceLocator.Graph.RemoveZone(id);
        Log($"- Zone '{z.Name}' (ID {id}) deleted");
        Status($"Zone deleted.", ThemeHelper.Pink);
        Flash(Color.Red); SoundService.PlayAlertTone();
    }

    private void OnBFS(object? s, EventArgs e)
    {
        var zones = ServiceLocator.Graph.Graph.GetAllZones();
        if (zones.Count == 0) { Status("No zones.", ThemeHelper.Pink); return; }
        int startId = _grid.SelectedRows.Count > 0 ? (int)_grid.SelectedRows[0].Cells[0].Value : zones[0].Id;
        string desc = ServiceLocator.Graph.BFSDescription(startId);
        Log(desc); Status("BFS traversal complete!", ThemeHelper.Cyan);
        Flash(ThemeHelper.Cyan); SoundService.PlayBuildUpTone();
        RefreshGrid();
    }

    private void OnDFS(object? s, EventArgs e)
    {
        var zones = ServiceLocator.Graph.Graph.GetAllZones();
        if (zones.Count == 0) { Status("No zones.", ThemeHelper.Pink); return; }
        int startId = _grid.SelectedRows.Count > 0 ? (int)_grid.SelectedRows[0].Cells[0].Value : zones[0].Id;
        string desc = ServiceLocator.Graph.DFSDescription(startId);
        Log(desc); Status("DFS traversal complete!", ThemeHelper.Purple);
        Flash(ThemeHelper.Purple); SoundService.PlayPeakTone();
        RefreshGrid();
    }

    private void OnSort(object? s, EventArgs e)
    {
        var sorted = AlgorithmService.BubbleSortByDensity(ServiceLocator.Graph.Graph.GetAllZones());
        Log("Bubble sort by density → " + string.Join(" › ", sorted.Select(z => $"{z.Name}({z.CrowdDensity:P0})")));
        Status("Sorted by crowd density (bubble sort)!", ThemeHelper.Gold);
        Flash(ThemeHelper.Gold); SoundService.PlayChillTone();
        RefreshGrid(sorted);
    }

    private void OnAddEdge(object? s, EventArgs e)
    {
        if (_cmbFrom.SelectedItem is not Zone from || _cmbTo.SelectedItem is not Zone to) { Status("Select both zones.", ThemeHelper.Pink); return; }
        if (from.Id == to.Id) { Status("Can't connect zone to itself.", ThemeHelper.Pink); return; }
        float w = float.TryParse(_txtW.Text, out float wf) ? Math.Clamp(wf, 0.1f, 10f) : 1f;
        ServiceLocator.Graph.AddEdge(from.Id, to.Id, w);
        Log($"Edge: '{from.Name}' ↔ '{to.Name}'  w={w:F1}");
        Status($"Connected '{from.Name}' ↔ '{to.Name}'", ThemeHelper.Cyan);
        Flash(ThemeHelper.Cyan); SoundService.PlayChillTone();
    }

    // ── Club action buttons ───────────────────────────────────────────────────
    private void OnDrinks(object? s, EventArgs e)
    {
        Color[] drinkColors = { Color.Goldenrod, Color.DeepSkyBlue, Color.LimeGreen, Color.OrangeRed, Color.MediumOrchid };
        for (int i = 0; i < 35; i++)
            _bubbles.Add((_rng.Next(18, Width - 40), _rng.Next(Height / 2, Height - 40),
                          1.2f + (float)_rng.NextDouble() * 2.5f,
                          5 + (float)_rng.NextDouble() * 14,
                          drinkColors[_rng.Next(drinkColors.Length)]));

        float price = 8.5f + (float)_rng.NextDouble() * 22f;
        int qty  = _rng.Next(4, 12);
        float total = price * qty;
        _revenue += total;
        _lblRev.Text = $"£ {_revenue:F2}";

        var bar = ServiceLocator.Graph.Graph.GetAllZones().FirstOrDefault(z => z.Name.Contains("Bar"));
        if (bar != null) bar.Energy = Math.Min(100, bar.Energy + 18);

        Log($"🍹 {qty}× drinks @ £{price:F2} = +£{total:F2}  |  Bar energy boosted!");
        Status($"Round of drinks served! +£{total:F2}", ThemeHelper.Gold);
        Flash(Color.Goldenrod); SoundService.PlayDrinkSound();
    }

    private void OnMoneyTransfer(object? s, EventArgs e)
    {
        string[] syms = { "$", "£", "€", "$", "£", "$$", "£££" };
        for (int i = 0; i < 40; i++)
            _coins.Add((_rng.Next(20, Width - 50), _rng.Next(-80, -5),
                        1.8f + (float)_rng.NextDouble() * 3.5f, 1.0f,
                        syms[_rng.Next(syms.Length)]));

        float amount = 500f + (float)_rng.NextDouble() * 9500f;
        _revenue += amount;
        _lblRev.Text = $"£ {_revenue:F2}";
        Log($"💵 TRANSFER received: +£{amount:F2}  →  Total: £{_revenue:F2}");
        Status($"Ka-ching! +£{amount:F2} transferred in!", ThemeHelper.Green);
        Flash(Color.FromArgb(0, 200, 80)); SoundService.PlayCashSound();
    }

    private void OnVIPUpgrade(object? s, EventArgs e)
    {
        // Gold star particles + premium coins
        for (int i = 0; i < 30; i++)
            _coins.Add((_rng.Next(100, Width - 100), _rng.Next(-60, 10),
                        2.5f + (float)_rng.NextDouble() * 2f, 1.0f, "★"));

        float fee = 150f + (float)_rng.NextDouble() * 850f;
        _revenue += fee;
        _lblRev.Text = $"£ {_revenue:F2}";

        var vip = ServiceLocator.Graph.Graph.GetAllZones().FirstOrDefault(z => z.Name.Contains("VIP"));
        if (vip != null) { vip.Energy = 100; vip.CurrentCrowd = Math.Min(vip.Capacity, vip.CurrentCrowd + 8); }

        Log($"👑 VIP TABLE UPGRADE booked – £{fee:F2}  |  VIP zone energy maxed!");
        Status($"VIP table upgraded! £{fee:F2} charged!", ThemeHelper.Purple);
        Flash(ThemeHelper.Purple); SoundService.PlayVIPSound();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private void RefreshGrid(List<Zone>? list = null)
    {
        _grid.Rows.Clear();
        foreach (var z in list ?? ServiceLocator.Graph.Graph.GetAllZones())
            _grid.Rows.Add(z.Id, z.Name, z.Capacity, z.CurrentCrowd,
                $"{z.CrowdDensity:P0}", $"{z.Energy:F0}", z.IsActive ? "Active" : "Idle");
        RefreshDS();
    }

    private void RefreshEdgeCombos()
    {
        var zones = ServiceLocator.Graph.Graph.GetAllZones();
        _cmbFrom.Items.Clear(); _cmbTo.Items.Clear();
        foreach (var z in zones) { _cmbFrom.Items.Add(z); _cmbTo.Items.Add(z); }
        if (zones.Count > 0) { _cmbFrom.SelectedIndex = 0; _cmbTo.SelectedIndex = Math.Min(1, zones.Count - 1); }
    }

    private void RefreshDS()
    {
        _lbDS.Items.Clear();
        _lbDS.Items.Add("─ ArrayList ─────────────────");
        foreach (var o in AlgorithmService.ZoneArrayList) _lbDS.Items.Add($"  {o}");
        _lbDS.Items.Add("─ SortedList (name→zone) ────");
        foreach (System.Collections.DictionaryEntry de in AlgorithmService.ZoneSortedList)
            _lbDS.Items.Add($"  {de.Key} → crowd {((Zone)de.Value!).CurrentCrowd}");
        _lbDS.Items.Add("─ Hashtable (id→crowd) ──────");
        foreach (System.Collections.DictionaryEntry de in AlgorithmService.CrowdHashtable)
            _lbDS.Items.Add($"  ID {de.Key} → {de.Value} ppl");
        _lbDS.Items.Add("─ Dictionary<id,Zone> ───────");
        foreach (var kv in AlgorithmService.ZoneDict)
            _lbDS.Items.Add($"  [{kv.Key}] {kv.Value.Name}");
    }

    private void Flash(Color c) { _flashC = c; _flash = true; _flashTick = 12; }
    private void Status(string msg, Color c) { _lblStatus.Text = msg; _lblStatus.ForeColor = c; }
    private void Log(string msg)
    {
        _logBox.Items.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {msg}");
        if (_logBox.Items.Count > 200) _logBox.Items.RemoveAt(_logBox.Items.Count - 1);
    }

    private static GroupBox GB(string t, int x, int y, int w, int h) => new()
        { Text = t, Location = new Point(x,y), Size = new Size(w,h),
          ForeColor = ThemeHelper.TextLo, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
          BackColor = ThemeHelper.PanelBg };

    private static TextBox Txt(string ph) => new()
        { BackColor = ThemeHelper.CardBg, ForeColor = ThemeHelper.TextHi,
          BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9.5f),
          PlaceholderText = ph };

    private static ComboBox Cmb() => new()
        { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = ThemeHelper.CardBg,
          ForeColor = ThemeHelper.TextHi, FlatStyle = FlatStyle.Flat,
          Font = new Font("Segoe UI", 9f) };

    protected override void OnFormClosing(FormClosingEventArgs e) { _timer.Stop(); base.OnFormClosing(e); }
}
