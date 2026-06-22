using DiscoControlCentre.Helpers;
using DiscoControlCentre.Models;
using DiscoControlCentre.Services;

namespace DiscoControlCentre.Forms;

public class MusicMixerForm : Form
{
    private readonly MusicMixerService _ms = ServiceLocator.Music;

    // ─── Controls ─────────────────────────────────────────────────────────────
    private Label     _lblTrack     = null!;
    private Label     _lblArtist    = null!;
    private Label     _lblBPM       = null!;
    private Label     _lblMood      = null!;
    private Label     _lblProgress  = null!;
    private PictureBox _pbProgress  = null!;
    private PictureBox _pbWave      = null!;
    private Button    _btnPlay      = null!;
    private Button    _btnPause     = null!;
    private Button    _btnStop      = null!;
    private Button    _btnNext      = null!;
    private ComboBox  _cmbMood      = null!;
    private Button    _btnSetMood   = null!;
    private ListBox   _lbQueue      = null!;
    private ListBox   _lbHistory    = null!;
    private ListBox   _lbTree       = null!;
    private ListBox   _lbLog        = null!;
    private Button    _btnMerge     = null!;
    private Button    _btnPerms     = null!;
    private Button    _btnCombos    = null!;
    private Button    _btnSortBPM   = null!;
    private TextBox   _txtDJName    = null!;
    private Button    _btnValidDJ   = null!;
    private System.Windows.Forms.Timer _timer = null!;
    private float _wavePhase;

    public MusicMixerForm()
    {
        BuildUI();
        RefreshAll();
        _timer.Start();
    }

    // ─── Build UI ─────────────────────────────────────────────────────────────
    private void BuildUI()
    {
        ThemeHelper.ApplyDarkForm(this);
        Text          = "DJ Music Mixer";
        Size          = new Size(1040, 740);
        StartPosition = FormStartPosition.CenterScreen;

        // ── Title ────────────────────────────────────────────────────────────
        var lbl = ThemeHelper.MakeLabel("DJ MUSIC MIXER SYSTEM", 16f, FontStyle.Bold, ThemeHelper.Pink);
        lbl.Bounds = new Rectangle(10, 8, 600, 32);

        // ── Now playing panel ────────────────────────────────────────────────
        var pNow = new Panel { Bounds = new Rectangle(10, 44, 680, 140), BackColor = ThemeHelper.PanelBg };

        var lNow = ThemeHelper.MakeLabel("NOW PLAYING", 8f, FontStyle.Bold, ThemeHelper.TextLo);
        lNow.Location = new Point(8, 6);

        _lblTrack = ThemeHelper.MakeLabel("—", 15f, FontStyle.Bold, ThemeHelper.Cyan);
        _lblTrack.Bounds    = new Rectangle(8, 22, 660, 30);
        _lblTrack.AutoSize  = false;
        _lblTrack.Ellipsis();

        _lblArtist = ThemeHelper.MakeLabel("—", 10f);
        _lblArtist.Location = new Point(8, 54);

        _lblBPM = ThemeHelper.MakeLabel("BPM: —", 10f, FontStyle.Bold, ThemeHelper.Gold);
        _lblBPM.Location = new Point(8, 72);

        _lblMood = ThemeHelper.MakeLabel("Mood: —", 10f, FontStyle.Bold);
        _lblMood.Location = new Point(120, 72);

        _lblProgress = ThemeHelper.MakeLabel("0:00 / 0:00", 8.5f, FontStyle.Regular, ThemeHelper.TextLo);
        _lblProgress.Location = new Point(8, 92);

        _pbProgress = new PictureBox { Bounds = new Rectangle(8, 110, 660, 10), BackColor = ThemeHelper.CardBg };
        _pbProgress.Paint += OnProgressPaint;

        pNow.Controls.AddRange(new Control[] { lNow, _lblTrack, _lblArtist, _lblBPM, _lblMood, _lblProgress, _pbProgress });

        // ── Waveform visualiser ──────────────────────────────────────────────
        _pbWave = new PictureBox { Bounds = new Rectangle(10, 190, 680, 80), BackColor = ThemeHelper.CardBg };
        _pbWave.Paint += OnWavePaint;

        // ── Transport controls ───────────────────────────────────────────────
        var pTrans = new Panel { Bounds = new Rectangle(10, 278, 680, 56), BackColor = ThemeHelper.PanelBg };

        _btnPlay  = ThemeHelper.MakeButton("▶  PLAY",  ThemeHelper.Green,              130, 38);
        _btnPause = ThemeHelper.MakeButton("⏸  PAUSE", ThemeHelper.Gold,               130, 38);
        _btnStop  = ThemeHelper.MakeButton("■  STOP",  Color.FromArgb(180, 30, 30),    130, 38);
        _btnNext  = ThemeHelper.MakeButton("⏭  NEXT",  ThemeHelper.Purple,             130, 38);

        _btnPlay.Location  = new Point(8,   9);
        _btnPause.Location = new Point(142, 9);
        _btnStop.Location  = new Point(276, 9);
        _btnNext.Location  = new Point(410, 9);

        pTrans.Controls.AddRange(new Control[] { _btnPlay, _btnPause, _btnStop, _btnNext });

        // ── Mood selector ────────────────────────────────────────────────────
        var pMood = new Panel { Bounds = new Rectangle(10, 340, 680, 48), BackColor = ThemeHelper.PanelBg };

        var lMood = ThemeHelper.MakeLabel("SET MOOD:", 9f, FontStyle.Bold, ThemeHelper.TextLo);
        lMood.Location = new Point(8, 14);

        _cmbMood = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor     = ThemeHelper.CardBg,
            ForeColor     = ThemeHelper.TextHi,
            Location      = new Point(88, 10),
            Width         = 130,
            Font          = new Font("Segoe UI", 9.5f)
        };
        foreach (var m in Enum.GetNames<Mood>()) _cmbMood.Items.Add(m);
        _cmbMood.SelectedIndex = 0;

        _btnSetMood = ThemeHelper.MakeButton("APPLY MOOD", ThemeHelper.Pink, 120, 30);
        _btnSetMood.Location = new Point(226, 9);

        pMood.Controls.AddRange(new Control[] { lMood, _cmbMood, _btnSetMood });

        // ── DJ Name validator ────────────────────────────────────────────────
        var pDJ = new Panel { Bounds = new Rectangle(10, 394, 680, 48), BackColor = ThemeHelper.PanelBg };
        var lDJ = ThemeHelper.MakeLabel("DJ Name (Regex):", 9f); lDJ.Location = new Point(8, 14);
        _txtDJName = new TextBox
        {
            Text = "DJ Apex", Location = new Point(140, 10), Width = 160,
            BackColor = ThemeHelper.CardBg, ForeColor = ThemeHelper.TextHi,
            BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9.5f)
        };
        _btnValidDJ = ThemeHelper.MakeButton("VALIDATE", ThemeHelper.Cyan, 100, 28);
        _btnValidDJ.Location = new Point(308, 10);
        pDJ.Controls.AddRange(new Control[] { lDJ, _txtDJName, _btnValidDJ });

        // ── Algorithm buttons ────────────────────────────────────────────────
        var pAlgo = new Panel { Bounds = new Rectangle(10, 448, 680, 48), BackColor = ThemeHelper.PanelBg };
        _btnSortBPM = ThemeHelper.MakeButton("SORT BY BPM",    ThemeHelper.Gold,   130, 34);
        _btnMerge   = ThemeHelper.MakeButton("MERGE LISTS",    ThemeHelper.Purple, 130, 34);
        _btnPerms   = ThemeHelper.MakeButton("PERMUTATIONS(4)",ThemeHelper.Pink,   140, 34);
        _btnCombos  = ThemeHelper.MakeButton("COMBOS(6,3)",    ThemeHelper.Cyan,   130, 34);

        _btnSortBPM.Location = new Point(4,   7);
        _btnMerge.Location   = new Point(138, 7);
        _btnPerms.Location   = new Point(272, 7);
        _btnCombos.Location  = new Point(416, 7);
        pAlgo.Controls.AddRange(new Control[] { _btnSortBPM, _btnMerge, _btnPerms, _btnCombos });

        // ── Right panel: Queue, History, Tree ────────────────────────────────
        var lQ = ThemeHelper.MakeLabel("PLAY QUEUE (Queue<DJTrack>)", 8.5f, FontStyle.Bold, ThemeHelper.TextLo);
        lQ.Bounds = new Rectangle(704, 44, 320, 18);
        _lbQueue = ThemeHelper.MakeListBox();
        _lbQueue.Bounds = new Rectangle(704, 64, 320, 140);

        var lH = ThemeHelper.MakeLabel("RECENTLY PLAYED (Stack<DJTrack>)", 8.5f, FontStyle.Bold, ThemeHelper.TextLo);
        lH.Bounds = new Rectangle(704, 214, 320, 18);
        _lbHistory = ThemeHelper.MakeListBox();
        _lbHistory.Bounds = new Rectangle(704, 234, 320, 120);

        var lT = ThemeHelper.MakeLabel("PLAYLIST TREE", 8.5f, FontStyle.Bold, ThemeHelper.TextLo);
        lT.Bounds = new Rectangle(704, 364, 320, 18);
        _lbTree = ThemeHelper.MakeListBox();
        _lbTree.Bounds = new Rectangle(704, 384, 320, 168);
        _lbTree.Font   = new Font("Consolas", 8f);

        // ── Log ──────────────────────────────────────────────────────────────
        var lLog = ThemeHelper.MakeLabel("OUTPUT / LOG", 8.5f, FontStyle.Bold, ThemeHelper.TextLo);
        lLog.Bounds = new Rectangle(10, 502, 200, 18);
        _lbLog = ThemeHelper.MakeListBox();
        _lbLog.Bounds = new Rectangle(10, 522, 680, 180);
        _lbLog.HorizontalScrollbar = true;

        // ── Timer ────────────────────────────────────────────────────────────
        _timer = new System.Windows.Forms.Timer { Interval = 500 };
        _timer.Tick += OnTick;

        // ── Wire events ──────────────────────────────────────────────────────
        _btnPlay.Click     += (_, _) => { _ms.Play();  Log("▶ Play"); RefreshAll(); };
        _btnPause.Click    += (_, _) => { _ms.Pause(); Log("⏸ Pause"); RefreshAll(); };
        _btnStop.Click     += (_, _) => { _ms.Stop();  Log("■ Stop");  RefreshAll(); };
        _btnNext.Click     += (_, _) => { _ms.Next();  Log("⏭ Next track"); RefreshAll(); };
        _btnSetMood.Click  += OnSetMood;
        _btnValidDJ.Click  += OnValidateDJ;
        _btnSortBPM.Click  += OnSortBPM;
        _btnMerge.Click    += OnMerge;
        _btnPerms.Click    += OnPermutations;
        _btnCombos.Click   += OnCombinations;

        _ms.TrackChanged += t => { if (!IsDisposed) Invoke(RefreshAll); };
        _ms.MoodChanged  += m => { if (!IsDisposed) Invoke(RefreshAll); };

        Controls.AddRange(new Control[] {
            lbl, pNow, _pbWave, pTrans, pMood, pDJ, pAlgo,
            lQ, _lbQueue, lH, _lbHistory, lT, _lbTree,
            lLog, _lbLog
        });
    }

    // ─── Tick ─────────────────────────────────────────────────────────────────
    private void OnTick(object? s, EventArgs e)
    {
        _wavePhase += 0.3f;
        _pbProgress.Invalidate();
        _pbWave.Invalidate();

        if (_ms.IsPlaying)
        {
            int el = _ms.Elapsed;
            int du = _ms.Duration;
            _lblProgress.Text = $"{el / 60}:{el % 60:D2} / {du / 60}:{du % 60:D2}";
        }
    }

    // ─── Refresh ──────────────────────────────────────────────────────────────
    private void RefreshAll()
    {
        // Now playing
        if (_ms.Current is { } t)
        {
            _lblTrack.Text  = t.Title;
            _lblArtist.Text = $"Artist: {t.Artist}";
            _lblBPM.Text    = $"BPM: {t.BPM}";
            _lblMood.Text   = $"Mood: {t.Mood}";
            _lblMood.ForeColor = MoodColor(t.Mood);
        }
        else
        {
            _lblTrack.Text  = "— No track —";
            _lblArtist.Text = "";
            _lblBPM.Text    = "BPM: —";
            _lblMood.Text   = "Mood: —";
        }

        // Queue
        _lbQueue.Items.Clear();
        foreach (var item in _ms.Queue)
            _lbQueue.Items.Add(item.ToString());

        // History (Stack)
        _lbHistory.Items.Clear();
        foreach (var item in _ms.History)
            _lbHistory.Items.Add(item.ToString());

        // Tree
        _lbTree.Items.Clear();
        foreach (var line in _ms.Tree.ToDisplayLines())
            _lbTree.Items.Add(line);
    }

    // ─── Algorithm handlers ───────────────────────────────────────────────────
    private void OnSetMood(object? s, EventArgs e)
    {
        if (_cmbMood.SelectedItem is string moodStr && Enum.TryParse<Mood>(moodStr, out var mood))
        {
            _ms.SetMood(mood);
            Log($"Mood set to {mood}. Matching tracks added to queue.");
            RefreshAll();
        }
    }

    private void OnValidateDJ(object? s, EventArgs e)
    {
        var (ok, msg) = AlgorithmService.ValidateDJName(_txtDJName.Text);
        Log(ok ? $"✔ '{_txtDJName.Text}' is a valid DJ name." : $"✖ {msg}");
    }

    private void OnSortBPM(object? s, EventArgs e)
    {
        var sorted = _ms.SortedByBPM();
        Log("── Library sorted by BPM (ascending) ─────────────────────");
        foreach (var t in sorted)
            Log($"   {t.BPM,3} BPM  |  {t.Artist,-14}  |  {t.Title}  [{t.Mood}]");
    }

    private void OnMerge(object? s, EventArgs e)
    {
        var alt = new List<DJTrack>
        {
            new(101, "Club Flash",  "DJ Neon",   160, Mood.Peak, 138, 0.88f),
            new(102, "Deep Drive",  "DJ Neon",   195, Mood.Chill, 88, 0.22f),
            new(103, "Warp Factor", "DJ Warp",   170, Mood.Drop,  152, 0.98f),
        };
        var merged = _ms.MergeWith(alt);
        Log($"── Merge Sort (sorted by BPM): {merged.Count} total tracks ────────");
        foreach (var t in merged)
            Log($"   {t.BPM,3} BPM  |  {t.Artist,-14}  |  {t.Title}");
        Log("   Stack<DJTrack> recently played: " +
            string.Join(", ", AlgorithmService.RecentlyPlayed.Take(3).Select(t => t.Title)));
    }

    private void OnPermutations(object? s, EventArgs e)
    {
        var perms = _ms.TrackPermutations(4);
        Log($"── Permutations P(4,4) = {perms.Count} orderings ──────────────");
        foreach (var p in perms.Take(6))
            Log("   " + string.Join(" → ", p.Select(t => t.Title)));
        if (perms.Count > 6) Log($"   ... and {perms.Count - 6} more.");
    }

    private void OnCombinations(object? s, EventArgs e)
    {
        var combos = _ms.TrackCombinations(6, 3);
        Log($"── Combinations C(6,3) = {combos.Count} ──────────────────────────");
        foreach (var c in combos)
            Log("   " + string.Join(" + ", c.Select(t => t.Title)));
        Log("   Queue<DJTrack> count in AlgorithmService: " + AlgorithmService.PlayQueue.Count);
    }

    // ─── Paint ────────────────────────────────────────────────────────────────
    private void OnProgressPaint(object? s, PaintEventArgs e)
    {
        var g = e.Graphics;
        var pb = (PictureBox)s!;
        g.FillRectangle(new SolidBrush(ThemeHelper.CardBg), 0, 0, pb.Width, pb.Height);
        if (_ms.Current is not null)
        {
            int fw = (int)(pb.Width * _ms.Progress);
            if (fw > 0)
            {
                Color mc = MoodColor(_ms.CurrentMood);
                using var br = new SolidBrush(mc);
                g.FillRectangle(br, 0, 0, fw, pb.Height);
            }
        }
    }

    private void OnWavePaint(object? s, PaintEventArgs e)
    {
        var g  = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var pb = (PictureBox)s!;
        int w  = pb.Width, h = pb.Height;

        g.FillRectangle(new SolidBrush(ThemeHelper.CardBg), 0, 0, w, h);

        if (!_ms.IsPlaying) return;

        float intensity = _ms.Intensity;
        float bpm       = _ms.Current?.BPM ?? 120;
        float freq      = bpm / 60f * 0.8f;
        Color wc = MoodColor(_ms.CurrentMood);

        using var pen = new Pen(Color.FromArgb(200, wc), 2f);
        var pts = new PointF[w];
        for (int x = 0; x < w; x++)
        {
            float t    = x / (float)w;
            float amp  = h * 0.35f * intensity;
            float y1   = MathF.Sin((t * freq * 14 + _wavePhase) * MathF.PI * 2) * amp;
            float y2   = MathF.Sin((t * freq * 7  + _wavePhase * 0.5f) * MathF.PI * 2) * amp * 0.5f;
            pts[x] = new PointF(x, h / 2f + y1 + y2);
        }
        g.DrawLines(pen, pts);

        // Glow duplicate
        using var penGlow = new Pen(Color.FromArgb(50, wc), 5f);
        g.DrawLines(penGlow, pts);

        // BPM label
        string bpmStr = $"  {(int)bpm} BPM  ♦  Intensity {intensity:P0}";
        g.DrawString(bpmStr, new Font("Segoe UI", 8f, FontStyle.Bold),
            new SolidBrush(ThemeHelper.TextLo), 4, 4);
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────
    private static Color MoodColor(Mood m) => m switch
    {
        Mood.Chill   => ThemeHelper.Cyan,
        Mood.BuildUp => ThemeHelper.Purple,
        Mood.Peak    => ThemeHelper.Pink,
        Mood.Drop    => ThemeHelper.Gold,
        _            => ThemeHelper.TextHi
    };

    private void Log(string msg) => _lbLog.Items.Insert(0, msg);

    protected override void OnFormClosing(FormClosingEventArgs e) { _timer.Stop(); base.OnFormClosing(e); }
}

// Extension to handle ellipsis text in Label
internal static class LabelExt
{
    public static void Ellipsis(this Label lbl) { }
}
