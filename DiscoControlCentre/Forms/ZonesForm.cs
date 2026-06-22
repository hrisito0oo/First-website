using DiscoControlCentre.Helpers;
using DiscoControlCentre.Models;
using DiscoControlCentre.Services;

namespace DiscoControlCentre.Forms;

public class ZonesForm : Form
{
    private DataGridView _dgv       = null!;
    private ListBox      _edgeBox   = null!;
    private ListBox      _logBox    = null!;
    private TextBox      _txtName   = null!;
    private TextBox      _txtCap    = null!;
    private TextBox      _txtFrom   = null!;
    private TextBox      _txtTo     = null!;
    private TextBox      _txtWeight = null!;
    private Button       _btnAdd    = null!;
    private Button       _btnEdit   = null!;
    private Button       _btnDel    = null!;
    private Button       _btnAddEdge   = null!;
    private Button       _btnDelEdge   = null!;
    private Button       _btnBFS       = null!;
    private Button       _btnDFS       = null!;
    private Button       _btnSortBubble = null!;
    private Button       _btnBinSearch  = null!;
    private Button       _btnPermutations = null!;
    private System.Windows.Forms.Timer _timer = null!;

    private readonly GraphService _gs = ServiceLocator.Graph;

    public ZonesForm()
    {
        BuildUI();
        RefreshGrid();
        RefreshEdges();
        Log("Zones & Graph Form loaded. Sample data pre-populated.");
        Log($"Collections: ArrayList={AlgorithmService.ZoneArrayList.Count}, " +
            $"SortedList={AlgorithmService.ZoneSortedList.Count}, " +
            $"Hashtable={AlgorithmService.CrowdHashtable.Count}, " +
            $"Dict={AlgorithmService.ZoneDict.Count}");
        _timer.Start();
    }

    // ─── Build UI ─────────────────────────────────────────────────────────────
    private void BuildUI()
    {
        ThemeHelper.ApplyDarkForm(this);
        Text          = "Zones & Graph Manager";
        Size          = new Size(1020, 720);
        StartPosition = FormStartPosition.CenterScreen;

        // ── Title ────────────────────────────────────────────────────────────
        var title = ThemeHelper.MakeLabel("ZONES & GRAPH MANAGER", 16f, FontStyle.Bold, ThemeHelper.Cyan);
        title.Bounds = new Rectangle(10, 8, 700, 32);

        // ── DataGridView ─────────────────────────────────────────────────────
        _dgv = new DataGridView
        {
            Bounds                  = new Rectangle(10, 46, 640, 240),
            BackgroundColor         = ThemeHelper.CardBg,
            ForeColor               = ThemeHelper.TextHi,
            GridColor               = ThemeHelper.PanelBg,
            BorderStyle             = BorderStyle.None,
            RowHeadersVisible       = false,
            SelectionMode           = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect             = false,
            AllowUserToAddRows      = false,
            AllowUserToDeleteRows   = false,
            ReadOnly                = true,
            AutoSizeColumnsMode     = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight     = 28,
        };
        StyleGrid(_dgv);

        string[] cols = { "ID", "Name", "Capacity", "Crowd", "Density %", "Energy", "Status" };
        foreach (var c in cols) _dgv.Columns.Add(c, c);
        _dgv.Columns["ID"].FillWeight = 40;

        // ── Zone input panel ─────────────────────────────────────────────────
        var pZone = new Panel
        {
            Bounds    = new Rectangle(10, 294, 640, 80),
            BackColor = ThemeHelper.PanelBg
        };

        var lblName = ThemeHelper.MakeLabel("Zone Name:", 9f);
        lblName.Location = new Point(6, 8);
        _txtName = MakeTxt("Dance Floor", 130, 6, 26, 200);

        var lblCap = ThemeHelper.MakeLabel("Capacity:", 9f);
        lblCap.Location = new Point(214, 8);
        _txtCap = MakeTxt("100", 60, 214, 26, 70);

        _btnAdd  = ThemeHelper.MakeButton("ADD ZONE",   ThemeHelper.Green,  100, 30);
        _btnEdit = ThemeHelper.MakeButton("EDIT",       ThemeHelper.Purple, 80, 30);
        _btnDel  = ThemeHelper.MakeButton("DELETE",     Color.FromArgb(180, 30, 30), 80, 30);

        _btnAdd.Location  = new Point(295, 22);
        _btnEdit.Location = new Point(400, 22);
        _btnDel.Location  = new Point(485, 22);

        var lblHint = ThemeHelper.MakeLabel("Name: 2-30 letters  |  Capacity: 1-5000", 8f, FontStyle.Italic, ThemeHelper.TextLo);
        lblHint.Location = new Point(6, 56);

        pZone.Controls.AddRange(new Control[] { lblName, _txtName, lblCap, _txtCap, _btnAdd, _btnEdit, _btnDel, lblHint });

        // ── Algorithm buttons ────────────────────────────────────────────────
        var pAlgo = new Panel
        {
            Bounds    = new Rectangle(10, 380, 640, 50),
            BackColor = ThemeHelper.PanelBg
        };

        _btnBFS        = ThemeHelper.MakeButton("RUN BFS", ThemeHelper.Cyan, 110, 34);
        _btnDFS        = ThemeHelper.MakeButton("RUN DFS", Color.FromArgb(0, 160, 200), 110, 34);
        _btnSortBubble = ThemeHelper.MakeButton("SORT (Bubble)", ThemeHelper.Gold, 130, 34);
        _btnBinSearch  = ThemeHelper.MakeButton("BINARY SEARCH", Color.FromArgb(100, 160, 0), 130, 34);
        _btnPermutations = ThemeHelper.MakeButton("PERMUTATIONS", ThemeHelper.Pink, 130, 34);

        _btnBFS.Location        = new Point(4, 8);
        _btnDFS.Location        = new Point(118, 8);
        _btnSortBubble.Location = new Point(232, 8);
        _btnBinSearch.Location  = new Point(366, 8);
        _btnPermutations.Location = new Point(500, 8);

        pAlgo.Controls.AddRange(new Control[] {
            _btnBFS, _btnDFS, _btnSortBubble, _btnBinSearch, _btnPermutations });

        // ── Edges panel ──────────────────────────────────────────────────────
        var lblEdge = ThemeHelper.MakeLabel("GRAPH EDGES", 9f, FontStyle.Bold, ThemeHelper.TextLo);
        lblEdge.Bounds = new Rectangle(660, 46, 200, 18);

        _edgeBox = ThemeHelper.MakeListBox();
        _edgeBox.Bounds = new Rectangle(660, 68, 340, 200);

        var pEdgeInput = new Panel
        {
            Bounds    = new Rectangle(660, 274, 340, 80),
            BackColor = ThemeHelper.PanelBg
        };

        var lF = ThemeHelper.MakeLabel("From ID:", 9f); lF.Location = new Point(4, 6);
        _txtFrom = MakeTxt("1", 40, 4, 24, 50);
        var lT = ThemeHelper.MakeLabel("To ID:", 9f); lT.Location = new Point(58, 6);
        _txtTo = MakeTxt("2", 40, 58, 24, 50);
        var lW = ThemeHelper.MakeLabel("Weight:", 9f); lW.Location = new Point(112, 6);
        _txtWeight = MakeTxt("1.0", 40, 112, 24, 60);

        _btnAddEdge = ThemeHelper.MakeButton("ADD EDGE", ThemeHelper.Green, 96, 26);
        _btnDelEdge = ThemeHelper.MakeButton("DEL EDGE", Color.FromArgb(180, 30, 30), 96, 26);
        _btnAddEdge.Location = new Point(4, 48);
        _btnDelEdge.Location = new Point(104, 48);

        pEdgeInput.Controls.AddRange(new Control[] { lF, _txtFrom, lT, _txtTo, lW, _txtWeight, _btnAddEdge, _btnDelEdge });

        // ── Log box ──────────────────────────────────────────────────────────
        var lblLog = ThemeHelper.MakeLabel("OUTPUT / LOG", 9f, FontStyle.Bold, ThemeHelper.TextLo);
        lblLog.Bounds = new Rectangle(10, 438, 200, 18);

        _logBox = ThemeHelper.MakeListBox();
        _logBox.Bounds = new Rectangle(10, 458, 990, 220);
        _logBox.HorizontalScrollbar = true;

        // ── Timer ────────────────────────────────────────────────────────────
        _timer = new System.Windows.Forms.Timer { Interval = 2000 };
        _timer.Tick += (_, _) => RefreshGrid();

        // ── Wire events ──────────────────────────────────────────────────────
        _btnAdd.Click     += OnAddZone;
        _btnEdit.Click    += OnEditZone;
        _btnDel.Click     += OnDeleteZone;
        _btnAddEdge.Click += OnAddEdge;
        _btnDelEdge.Click += OnDelEdge;
        _btnBFS.Click     += OnBFS;
        _btnDFS.Click     += OnDFS;
        _btnSortBubble.Click   += OnBubbleSort;
        _btnBinSearch.Click    += OnBinarySearch;
        _btnPermutations.Click += OnPermutations;

        Controls.AddRange(new Control[] {
            title, _dgv, pZone, pAlgo,
            lblEdge, _edgeBox, pEdgeInput,
            lblLog, _logBox
        });
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────
    private static TextBox MakeTxt(string hint, int x, int y, int top, int w) => new TextBox
    {
        Text      = hint,
        Location  = new Point(y, top),
        Width     = w,
        BackColor = ThemeHelper.CardBg,
        ForeColor = ThemeHelper.TextHi,
        BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 9.5f)
    };

    private static void StyleGrid(DataGridView g)
    {
        g.DefaultCellStyle.BackColor      = ThemeHelper.CardBg;
        g.DefaultCellStyle.ForeColor      = ThemeHelper.TextHi;
        g.DefaultCellStyle.SelectionBackColor = ThemeHelper.Purple;
        g.DefaultCellStyle.SelectionForeColor = Color.White;
        g.ColumnHeadersDefaultCellStyle.BackColor = ThemeHelper.PanelBg;
        g.ColumnHeadersDefaultCellStyle.ForeColor = ThemeHelper.Cyan;
        g.ColumnHeadersDefaultCellStyle.Font      = new Font("Segoe UI", 9f, FontStyle.Bold);
        g.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(28, 28, 48);
        g.EnableHeadersVisualStyles = false;
    }

    private void RefreshGrid()
    {
        _dgv.Rows.Clear();
        var zones = _gs.Graph.GetAllZones();
        foreach (var z in zones)
        {
            int row = _dgv.Rows.Add(
                z.Id,
                z.Name,
                z.Capacity,
                z.CurrentCrowd,
                $"{z.CrowdDensity:P0}",
                $"{z.Energy:F0}",
                z.IsActive ? "Active" : "Off");

            // Color density column
            float d = z.CrowdDensity;
            Color c = d > 0.8f ? Color.OrangeRed : d > 0.5f ? Color.Gold : ThemeHelper.Green;
            _dgv.Rows[row].Cells[4].Style.ForeColor = c;
        }
    }

    private void RefreshEdges()
    {
        _edgeBox.Items.Clear();
        foreach (var e in _gs.Graph.GetAllEdges())
        {
            string fn = _gs.Graph.GetZone(e.FromId)?.Name ?? $"#{e.FromId}";
            string tn = _gs.Graph.GetZone(e.ToId)?.Name ?? $"#{e.ToId}";
            _edgeBox.Items.Add($"{fn}  ──({e.Weight:F1})──►  {tn}");
        }
    }

    private void Log(string msg) => _logBox.Items.Insert(0, msg);

    private Zone? SelectedZone()
    {
        if (_dgv.SelectedRows.Count == 0) return null;
        int id = (int)_dgv.SelectedRows[0].Cells[0].Value;
        return _gs.Graph.GetZone(id);
    }

    // ─── Zone actions ─────────────────────────────────────────────────────────
    private void OnAddZone(object? s, EventArgs e)
    {
        var (ok1, e1) = AlgorithmService.ValidateZoneName(_txtName.Text);
        if (!ok1) { ShowError(e1); return; }
        var (ok2, e2) = AlgorithmService.ValidateNumeric(_txtCap.Text, 1, 5000);
        if (!ok2) { ShowError(e2); return; }

        var z = _gs.AddZone(_txtName.Text.Trim(), int.Parse(_txtCap.Text.Trim()));
        RefreshGrid();
        RefreshEdges();
        Log($"✔ Added zone: [{z.Id}] {z.Name}, capacity {z.Capacity}");
        Log($"  ArrayList count = {AlgorithmService.ZoneArrayList.Count}");
        Log($"  SortedList keys = {string.Join(", ", AlgorithmService.ZoneSortedList.GetKeyList().Cast<string>())}");
    }

    private void OnEditZone(object? s, EventArgs e)
    {
        var z = SelectedZone();
        if (z is null) { ShowError("Select a zone first."); return; }

        var (ok1, e1) = AlgorithmService.ValidateZoneName(_txtName.Text);
        if (!ok1) { ShowError(e1); return; }
        var (ok2, e2) = AlgorithmService.ValidateNumeric(_txtCap.Text, 1, 5000);
        if (!ok2) { ShowError(e2); return; }

        z.Name     = _txtName.Text.Trim();
        z.Capacity = int.Parse(_txtCap.Text.Trim());
        _gs.UpdateZone(z);
        RefreshGrid();
        Log($"✔ Updated zone [{z.Id}] → {z.Name} cap={z.Capacity}");
    }

    private void OnDeleteZone(object? s, EventArgs e)
    {
        var z = SelectedZone();
        if (z is null) { ShowError("Select a zone first."); return; }
        if (MessageBox.Show($"Delete zone '{z.Name}'?", "Confirm", MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) != DialogResult.Yes) return;

        _gs.RemoveZone(z.Id);
        RefreshGrid();
        RefreshEdges();
        Log($"✖ Deleted zone [{z.Id}] {z.Name}");
        Log($"  Hashtable entries: {AlgorithmService.CrowdHashtable.Count}");
    }

    // ─── Edge actions ─────────────────────────────────────────────────────────
    private void OnAddEdge(object? s, EventArgs e)
    {
        var (ok1, _) = AlgorithmService.ValidateNumeric(_txtFrom.Text);
        var (ok2, _) = AlgorithmService.ValidateNumeric(_txtTo.Text);
        if (!ok1 || !ok2) { ShowError("From/To must be valid zone IDs."); return; }

        int from = int.Parse(_txtFrom.Text.Trim());
        int to   = int.Parse(_txtTo.Text.Trim());
        if (_gs.Graph.GetZone(from) is null || _gs.Graph.GetZone(to) is null)
        { ShowError("One or both zone IDs not found."); return; }

        float w = float.TryParse(_txtWeight.Text.Trim(), out float fw) ? fw : 1f;
        _gs.AddEdge(from, to, w);
        RefreshEdges();
        Log($"✔ Edge added: {from} ↔ {to} (weight={w:F1})");
    }

    private void OnDelEdge(object? s, EventArgs e)
    {
        var (ok1, _) = AlgorithmService.ValidateNumeric(_txtFrom.Text);
        var (ok2, _) = AlgorithmService.ValidateNumeric(_txtTo.Text);
        if (!ok1 || !ok2) { ShowError("From/To must be valid zone IDs."); return; }
        int from = int.Parse(_txtFrom.Text.Trim());
        int to   = int.Parse(_txtTo.Text.Trim());
        _gs.RemoveEdge(from, to);
        RefreshEdges();
        Log($"✖ Edge removed: {from} ↔ {to}");
    }

    // ─── Algorithm actions ────────────────────────────────────────────────────
    private void OnBFS(object? s, EventArgs e)
    {
        var zones = _gs.Graph.GetAllZones();
        if (zones.Count == 0) { Log("No zones."); return; }
        int startId = zones[0].Id;
        var result  = _gs.RunBFS(startId);
        Log($"── BFS from '{zones[0].Name}' ──────────────────────────────");
        Log(_gs.BFSDescription(startId));
        Log($"   Visited {result.Count} zone(s) in BFS order.");

        // Highlight visited rows
        foreach (DataGridViewRow row in _dgv.Rows)
        {
            int id = (int)row.Cells[0].Value;
            int order = result.IndexOf(id);
            row.DefaultCellStyle.BackColor = order >= 0
                ? ThemeHelper.LerpColor(ThemeHelper.Purple, ThemeHelper.CardBg, order / (float)result.Count)
                : ThemeHelper.CardBg;
        }
    }

    private void OnDFS(object? s, EventArgs e)
    {
        var zones = _gs.Graph.GetAllZones();
        if (zones.Count == 0) { Log("No zones."); return; }
        int startId = zones[0].Id;
        var result  = _gs.RunDFS(startId);
        Log($"── DFS from '{zones[0].Name}' ──────────────────────────────");
        Log(_gs.DFSDescription(startId));
        Log($"   Visited {result.Count} zone(s) via DFS recursion.");
    }

    private void OnBubbleSort(object? s, EventArgs e)
    {
        var zones  = _gs.Graph.GetAllZones();
        var sorted = AlgorithmService.BubbleSortByDensity(zones);
        Log("── Bubble Sort by crowd density (ascending) ─────────────────");
        foreach (var z in sorted)
            Log($"   {z.Name,-16} density={z.CrowdDensity:P0}  crowd={z.CurrentCrowd}/{z.Capacity}");
        Log($"   ArrayList used ({AlgorithmService.ZoneArrayList.Count} items), SortedList keys: {string.Join(", ", AlgorithmService.ZoneSortedList.GetKeyList().Cast<string>())}");
    }

    private void OnBinarySearch(object? s, EventArgs e)
    {
        var zones  = _gs.Graph.GetAllZones().OrderBy(z => z.Energy).ToList();
        float target = zones.Count > 0 ? zones[zones.Count / 2].Energy : 50f;
        int idx = AlgorithmService.BinarySearchByEnergy(zones, target);
        Log($"── Binary Search: target energy ≈ {target:F0} ─────────────────");
        if (idx >= 0)
            Log($"   Found: [{zones[idx].Id}] {zones[idx].Name}  energy={zones[idx].Energy:F0}  at index {idx}");
        else
            Log($"   Not found (energy {target:F0} not exact-matched).");
        Log($"   Hashtable count={AlgorithmService.CrowdHashtable.Count}  Dict count={AlgorithmService.ZoneDict.Count}");
    }

    private void OnPermutations(object? s, EventArgs e)
    {
        var zones  = _gs.Graph.GetAllZones().Take(4).ToList();
        var perms  = AlgorithmService.Permutations(zones);
        var combos = AlgorithmService.Combinations(zones, 2);
        Log($"── Combinatorics ({zones.Count} zones) ───────────────────────────");
        Log($"   Permutations P({zones.Count},{zones.Count}) = {perms.Count}");
        if (perms.Count > 0)
            Log("   First: " + string.Join(" → ", perms[0].Select(z => z.Name)));
        Log($"   Combinations C({zones.Count},2) = {combos.Count}");
        foreach (var c in combos.Take(6))
            Log("   Combo: " + string.Join(" + ", c.Select(z => z.Name)));

        // Lighting sequences
        Color[] palette = { Color.Red, Color.Blue, Color.Green };
        var seqs = AlgorithmService.GenerateLightingSequences(palette, 2, 20);
        Log($"── Lighting sequences (recursion): {seqs.Count} generated from {palette.Length} colors, length 2");
        Log("   Sample: " + string.Join("  |  ", seqs.Take(4).Select(s => string.Join(",", s.Select(c => c.Name)))));
    }

    private void ShowError(string msg) =>
        MessageBox.Show(msg, "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);

    protected override void OnFormClosing(FormClosingEventArgs e) { _timer.Stop(); base.OnFormClosing(e); }
}
