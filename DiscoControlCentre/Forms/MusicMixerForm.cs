using DiscoControlCentre.Helpers;
using DiscoControlCentre.Models;
using DiscoControlCentre.Services;

namespace DiscoControlCentre.Forms;

public class MusicMixerForm : Form
{
    private readonly MusicMixerService _ms = ServiceLocator.Music;

    // ── Controls ──────────────────────────────────────────────────────────────
    private Label     _lblTrack    = null!;
    private Label     _lblArtist   = null!;
    private Label     _lblBPM      = null!;
    private Label     _lblMood     = null!;
    private Label     _lblTime     = null!;
    private PictureBox _pbProgress = null!;
    private PictureBox _pbViz      = null!;
    private Button    _btnPlay     = null!;
    private Button    _btnPause    = null!;
    private Button    _btnStop     = null!;
    private Button    _btnNext     = null!;
    private ComboBox  _cmbMood     = null!;
    private Button    _btnMood     = null!;
    private ListBox   _lbQueue     = null!;
    private ListBox   _lbHistory   = null!;
    private ListBox   _lbTree      = null!;
    private Button    _btnDrink    = null!;
    private Button    _btnVIP      = null!;
    private Button    _btnCash     = null!;
    private Label     _lblRevenue  = null!;
    private Label     _lblStatus   = null!;
    private PictureBox _pbFx       = null!;
    private System.Windows.Forms.Timer _uiTimer  = null!;
    private System.Windows.Forms.Timer _simTimer = null!;

    // ── Particle state ────────────────────────────────────────────────────────
    private readonly List<(float x, float y, float vx, float vy, float alpha, Color c, string sym)> _particles = new();
    private bool  _flash; Color _flashC; int _flashTick;
    private float _vizPhase;
    private float _revenue;
    private readonly Random _rng = new();

    public MusicMixerForm()
    {
        ThemeHelper.ApplyDarkForm(this);
        Text = "Music Mixer";
        Size = new Size(1000, 720);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
        RefreshAll();

        _ms.TrackChanged += t => { if (!IsDisposed) Invoke(RefreshAll); };
        _ms.MoodChanged  += m => { if (!IsDisposed) Invoke(RefreshAll); };

        _uiTimer  = new System.Windows.Forms.Timer { Interval = 30 };
        _uiTimer.Tick += UiTick;
        _uiTimer.Start();

        _simTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _simTimer.Tick += SimTick;
        _simTimer.Start();
    }

    // ── Layout ────────────────────────────────────────────────────────────────
    private void BuildUI()
    {
        // Header
        var hdr = ThemeHelper.MakeLabel("MUSIC MIXER", 20f, FontStyle.Bold, ThemeHelper.Pink);
        hdr.Bounds = new Rectangle(18, 10, 500, 36);

        _lblStatus = ThemeHelper.MakeLabel("Stopped", 10f, FontStyle.Bold, ThemeHelper.TextLo);
        _lblStatus.Bounds    = new Rectangle(640, 14, 342, 24);
        _lblStatus.TextAlign = ContentAlignment.MiddleRight;
        _lblStatus.AutoSize  = false;

        // ── Visualiser canvas ──────────────────────────────────────────────────
        _pbViz = new PictureBox { Bounds = new Rectangle(18, 52, 620, 130), BackColor = ThemeHelper.CardBg };
        _pbViz.Paint += PaintViz;

        // ── Now playing panel ──────────────────────────────────────────────────
        var grpNP = GB("NOW PLAYING", 18, 192, 620, 110);
        _lblTrack  = ThemeHelper.MakeLabel("— No Track —", 14f, FontStyle.Bold, ThemeHelper.Cyan); _lblTrack.Location  = new Point(10, 20);
        _lblArtist = ThemeHelper.MakeLabel("",             10f, FontStyle.Italic, ThemeHelper.TextLo);  _lblArtist.Location = new Point(10, 46);
        _lblBPM    = ThemeHelper.MakeLabel("",             9.5f); _lblBPM.Location   = new Point(10, 68);
        _lblMood   = ThemeHelper.MakeLabel("",             9.5f, FontStyle.Bold);    _lblMood.Location   = new Point(200, 68);
        _lblTime   = ThemeHelper.MakeLabel("0:00 / 0:00",  9.5f, color: ThemeHelper.TextLo); _lblTime.Location   = new Point(10, 88);
        grpNP.Controls.AddRange(new Control[] { _lblTrack, _lblArtist, _lblBPM, _lblMood, _lblTime });

        // ── Progress bar ──────────────────────────────────────────────────────
        _pbProgress = new PictureBox { Bounds = new Rectangle(18, 312, 620, 18), BackColor = ThemeHelper.CardBg };
        _pbProgress.Paint += PaintProgress;

        // ── Transport controls ────────────────────────────────────────────────
        _btnPlay  = ThemeHelper.MakeButton("▶  PLAY",  ThemeHelper.Green,         130, 46); _btnPlay.Bounds  = new Rectangle(18,  340, 130, 46);
        _btnPause = ThemeHelper.MakeButton("⏸  PAUSE", Color.FromArgb(160,100,0), 130, 46); _btnPause.Bounds = new Rectangle(158, 340, 130, 46);
        _btnStop  = ThemeHelper.MakeButton("■  STOP",  Color.FromArgb(160,30,30), 130, 46); _btnStop.Bounds  = new Rectangle(298, 340, 130, 46);
        _btnNext  = ThemeHelper.MakeButton("⏭  NEXT",  ThemeHelper.Cyan,          120, 46); _btnNext.Bounds  = new Rectangle(438, 340, 120, 46);

        // ── Mood selector ─────────────────────────────────────────────────────
        var grpMood = GB("SET MOOD", 18, 398, 260, 70);
        _cmbMood = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, BackColor = ThemeHelper.CardBg, ForeColor = ThemeHelper.TextHi, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10f), Bounds = new Rectangle(8, 22, 150, 30) };
        foreach (var m in Enum.GetValues<Mood>()) _cmbMood.Items.Add(m);
        _cmbMood.SelectedIndex = 0;
        _btnMood = ThemeHelper.MakeButton("APPLY", ThemeHelper.Purple, 80, 28); _btnMood.Location = new Point(168, 22);
        grpMood.Controls.AddRange(new Control[] { _cmbMood, _btnMood });

        // ── Club actions ──────────────────────────────────────────────────────
        var sepA = new Panel { BackColor = ThemeHelper.Gold, Bounds = new Rectangle(18, 480, 960, 1) };
        var lblA = ThemeHelper.MakeLabel("⚡  CLUB ACTIONS", 10f, FontStyle.Bold, ThemeHelper.Gold);
        lblA.Bounds = new Rectangle(18, 488, 220, 20);

        _btnDrink = ThemeHelper.MakeButton("🍸 SHOT ROUND",       Color.FromArgb(160, 80,  0),  155, 50); _btnDrink.Bounds = new Rectangle(18,  512, 155, 50); _btnDrink.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        _btnVIP   = ThemeHelper.MakeButton("👑 VIP BOOTH",        Color.FromArgb(120, 30, 180), 155, 50); _btnVIP.Bounds   = new Rectangle(183, 512, 155, 50); _btnVIP.Font   = new Font("Segoe UI", 10f, FontStyle.Bold);
        _btnCash  = ThemeHelper.MakeButton("💰 BAR TAB PAYOUT",   Color.FromArgb(0,  130, 50),  155, 50); _btnCash.Bounds  = new Rectangle(348, 512, 155, 50); _btnCash.Font  = new Font("Segoe UI", 10f, FontStyle.Bold);

        var lblRL = ThemeHelper.MakeLabel("REVENUE:", 9.5f, FontStyle.Bold, ThemeHelper.TextLo); lblRL.Bounds = new Rectangle(525, 515, 100, 20);
        _lblRevenue = ThemeHelper.MakeLabel("£ 0.00", 17f, FontStyle.Bold, ThemeHelper.Gold); _lblRevenue.Bounds = new Rectangle(525, 535, 220, 28);

        // ── Right panels ──────────────────────────────────────────────────────
        var grpQ = GB("QUEUE (Stack/Queue structures)", 648, 52, 334, 220);
        var lblQh = ThemeHelper.MakeLabel("Up Next:", 8.5f, FontStyle.Bold, ThemeHelper.TextLo); lblQh.Location = new Point(6, 18);
        _lbQueue = ThemeHelper.MakeListBox(); _lbQueue.Bounds = new Rectangle(6, 34, 321, 80);
        var lblHh = ThemeHelper.MakeLabel("Recently Played (Stack):", 8.5f, FontStyle.Bold, ThemeHelper.TextLo); lblHh.Location = new Point(6, 118);
        _lbHistory = ThemeHelper.MakeListBox(); _lbHistory.Bounds = new Rectangle(6, 134, 321, 80);
        grpQ.Controls.AddRange(new Control[] { lblQh, _lbQueue, lblHh, _lbHistory });

        var grpT = GB("PLAYLIST TREE (BFS/Tree traversal)", 648, 282, 334, 280);
        _lbTree = ThemeHelper.MakeListBox(); _lbTree.Bounds = new Rectangle(6, 18, 321, 255); _lbTree.Font = new Font("Consolas", 8f);
        grpT.Controls.Add(_lbTree);

        // ── Effect overlay ─────────────────────────────────────────────────────
        _pbFx = new PictureBox { Bounds = new Rectangle(0,0,1000,720), BackColor = Color.Transparent };
        _pbFx.Paint += PaintFx;

        Controls.AddRange(new Control[] {
            hdr, _lblStatus,
            _pbViz, grpNP, _pbProgress,
            _btnPlay, _btnPause, _btnStop, _btnNext,
            grpMood, sepA, lblA,
            _btnDrink, _btnVIP, _btnCash, lblRL, _lblRevenue,
            grpQ, grpT,
            _pbFx
        });

        _btnPlay.Click  += (_, _) => { _ms.Play();  SoundService.PlayChillTone();  RefreshAll(); };
        _btnPause.Click += (_, _) => { _ms.Pause(); SoundService.PlayAlertTone();  RefreshAll(); };
        _btnStop.Click  += (_, _) => { _ms.Stop();  SoundService.PlayAlertTone();  RefreshAll(); };
        _btnNext.Click  += (_, _) => { _ms.Next();  SoundService.PlayBuildUpTone(); RefreshAll(); };
        _btnMood.Click  += OnSetMood;
        _btnDrink.Click += OnShots;
        _btnVIP.Click   += OnVIPBooth;
        _btnCash.Click  += OnBarPayout;

        _pbFx.BringToFront();
    }

    // ── Timers ────────────────────────────────────────────────────────────────
    private void UiTick(object? s, EventArgs e)
    {
        _vizPhase += 0.12f * (0.3f + _ms.Intensity);
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            _particles[i] = (p.x + p.vx, p.y + p.vy, p.vx, p.vy + 0.05f, p.alpha - 0.016f, p.c, p.sym);
            if (_particles[i].alpha <= 0) _particles.RemoveAt(i);
        }
        if (_flash && --_flashTick <= 0) _flash = false;
        _pbViz.Invalidate(); _pbProgress.Invalidate(); _pbFx.Invalidate();
        UpdateNowPlaying();
    }

    private void SimTick(object? s, EventArgs e)
    {
        _ms.Tick();
        RefreshQueues();
    }

    // ── Paint ─────────────────────────────────────────────────────────────────
    private void PaintViz(object? s, PaintEventArgs e)
    {
        var g  = e.Graphics;
        var pb = (PictureBox)s!;
        int W  = pb.Width, H = pb.Height;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        // Dark bg gradient
        Color bgL = _ms.CurrentMood switch
        {
            Mood.Chill   => Color.FromArgb(0, 20, 60),
            Mood.BuildUp => Color.FromArgb(40, 0, 80),
            Mood.Peak    => Color.FromArgb(80, 0, 30),
            Mood.Drop    => Color.FromArgb(80, 40, 0),
            _            => ThemeHelper.DarkBg
        };
        using var bg = new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0,0,W,H), ThemeHelper.DarkBg, bgL, 0f);
        g.FillRectangle(bg, 0, 0, W, H);

        // Waveform bars
        int bars = 60;
        float bw = (float)W / bars;
        Color barColor = _ms.CurrentMood switch
        {
            Mood.Chill   => ThemeHelper.Cyan,
            Mood.BuildUp => ThemeHelper.Purple,
            Mood.Peak    => ThemeHelper.Pink,
            Mood.Drop    => ThemeHelper.Gold,
            _            => ThemeHelper.Cyan
        };

        for (int i = 0; i < bars; i++)
        {
            float phase = _vizPhase + i * 0.22f;
            float amp   = _ms.Intensity * (H * 0.42f);
            float h     = Math.Abs(MathF.Sin(phase) * amp) + amp * 0.1f;
            float x     = i * bw;
            float top   = H / 2f - h;

            int alpha = 180 + (int)(75 * _ms.Intensity);
            using var brush = new SolidBrush(Color.FromArgb(Math.Clamp(alpha, 0, 255), barColor));
            g.FillRectangle(brush, x + 1, top, bw - 2, h * 2);
        }

        // BPM label overlay
        if (_ms.Current != null)
        {
            using var f = new Font("Segoe UI", 9f, FontStyle.Bold);
            string bpmStr = $"{_ms.Current.BPM} BPM  ♦  {_ms.CurrentMood}";
            g.DrawString(bpmStr, f, new SolidBrush(Color.FromArgb(180, Color.White)), 8, 6);
        }
    }

    private void PaintProgress(object? s, PaintEventArgs e)
    {
        var g = e.Graphics;
        var pb = (PictureBox)s!;
        int W = pb.Width, H = pb.Height;
        g.FillRectangle(new SolidBrush(ThemeHelper.CardBg), 0, 0, W, H);
        int fw = (int)(W * _ms.Progress);
        if (fw > 0)
        {
            Color c = ThemeHelper.EnergyColor(_ms.Intensity * 100);
            using var br = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Rectangle(0,0,fw,H), ThemeHelper.Purple, c,
                System.Drawing.Drawing2D.LinearGradientMode.Horizontal);
            g.FillRectangle(br, 0, 0, fw, H);
        }
        g.DrawRectangle(new Pen(ThemeHelper.Purple, 1f), 0, 0, W-1, H-1);
    }

    private void PaintFx(object? s, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        if (_flash)
        {
            int a = (int)(_flashTick / 14f * 130);
            g.FillRectangle(new SolidBrush(Color.FromArgb(a, _flashC)), ClientRectangle);
        }
        using var f = new Font("Segoe UI", 15f, FontStyle.Bold);
        foreach (var (x, y, _, _, alpha, c, sym) in _particles)
        {
            int a = (int)(alpha * 255); if (a < 5) continue;
            g.DrawString(sym, f, new SolidBrush(Color.FromArgb(a, c)), x, y);
        }
    }

    // ── Button handlers ───────────────────────────────────────────────────────
    private void OnSetMood(object? s, EventArgs e)
    {
        if (_cmbMood.SelectedItem is not Mood mood) return;
        _ms.SetMood(mood);
        Action soundFn = mood switch
        {
            Mood.Chill   => SoundService.PlayChillTone,
            Mood.BuildUp => SoundService.PlayBuildUpTone,
            Mood.Peak    => SoundService.PlayPeakTone,
            Mood.Drop    => SoundService.PlayDropTone,
            _            => SoundService.PlayChillTone
        };
        soundFn();
        Color fc = mood switch
        {
            Mood.Chill   => ThemeHelper.Cyan,
            Mood.BuildUp => ThemeHelper.Purple,
            Mood.Peak    => ThemeHelper.Pink,
            Mood.Drop    => ThemeHelper.Gold,
            _            => ThemeHelper.TextHi
        };
        Flash(fc);
        Burst(fc, 18);
        _lblStatus.Text = $"Mood switched to {mood}!"; _lblStatus.ForeColor = fc;
        RefreshAll();
    }

    private void OnShots(object? s, EventArgs e)
    {
        Burst(Color.Goldenrod, 25, "🍸");
        float bill = 6.5f * _rng.Next(4, 14);
        _revenue += bill;
        UpdateRevenue();
        Flash(Color.Goldenrod); SoundService.PlayDrinkSound();
        _lblStatus.Text = $"Shot round! +£{bill:F2} on the bar!";
        _lblStatus.ForeColor = ThemeHelper.Gold;
    }

    private void OnVIPBooth(object? s, EventArgs e)
    {
        Burst(ThemeHelper.Purple, 30, "★");
        float fee = 200f + (float)_rng.NextDouble() * 800f;
        _revenue += fee;
        UpdateRevenue();
        Flash(ThemeHelper.Purple); SoundService.PlayVIPSound();
        _lblStatus.Text = $"VIP booth booked! +£{fee:F2}!";
        _lblStatus.ForeColor = ThemeHelper.Purple;
    }

    private void OnBarPayout(object? s, EventArgs e)
    {
        Burst(ThemeHelper.Green, 35, "£");
        float payout = 300f + (float)_rng.NextDouble() * 2700f;
        _revenue += payout;
        UpdateRevenue();
        Flash(ThemeHelper.Green); SoundService.PlayCashSound();
        _lblStatus.Text = $"Bar tab closed! +£{payout:F2} received!";
        _lblStatus.ForeColor = ThemeHelper.Green;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private void Burst(Color c, int count, string sym = "$")
    {
        float cx = Width / 2f, cy = Height / 2f;
        for (int i = 0; i < count; i++)
        {
            float angle = (float)_rng.NextDouble() * MathF.PI * 2;
            float speed = 1.5f + (float)_rng.NextDouble() * 4f;
            _particles.Add((cx, cy,
                MathF.Cos(angle) * speed,
                MathF.Sin(angle) * speed - 2f,
                1.0f, c, sym));
        }
    }

    private void Flash(Color c) { _flashC = c; _flash = true; _flashTick = 14; }
    private void UpdateRevenue() => _lblRevenue.Text = $"£ {_revenue:F2}";

    private void RefreshAll()
    {
        if (_ms.Current is { } t)
        {
            _lblTrack.Text  = t.Title;
            _lblArtist.Text = t.Artist;
            _lblBPM.Text    = $"{t.BPM} BPM";
            int el  = _ms.Elapsed, dur = _ms.Duration;
            _lblTime.Text   = $"{el / 60}:{el % 60:D2}  /  {dur / 60}:{dur % 60:D2}";
            _lblMood.Text   = $"Mood: {t.Mood}";
            _lblMood.ForeColor = t.Mood switch
            {
                Mood.Chill   => ThemeHelper.Cyan,
                Mood.BuildUp => ThemeHelper.Purple,
                Mood.Peak    => ThemeHelper.Pink,
                Mood.Drop    => ThemeHelper.Gold,
                _            => ThemeHelper.TextHi
            };
        }
        else
        {
            _lblTrack.Text = "— No Track —";
            _lblArtist.Text = _lblBPM.Text = _lblMood.Text = "";
            _lblTime.Text = "0:00 / 0:00";
        }
        _lblStatus.Text = _ms.IsPlaying ? $"Playing: {_ms.Current?.Title ?? "—"}" : "Stopped";
        _lblStatus.ForeColor = _ms.IsPlaying ? ThemeHelper.Green : ThemeHelper.TextLo;
        RefreshQueues();
        RefreshTree();
    }

    private void UpdateNowPlaying()
    {
        if (_ms.Current is null || !_ms.IsPlaying) return;
        int el = _ms.Elapsed, dur = _ms.Duration;
        _lblTime.Text = $"{el / 60}:{el % 60:D2}  /  {dur / 60}:{dur % 60:D2}";
    }

    private void RefreshQueues()
    {
        _lbQueue.Items.Clear();
        int i = 1;
        foreach (var t in _ms.Queue) _lbQueue.Items.Add($"  {i++}. {t}");
        if (_ms.Queue.Count == 0) _lbQueue.Items.Add("  (empty)");

        _lbHistory.Items.Clear();
        int j = 1;
        foreach (var t in _ms.History) _lbHistory.Items.Add($"  {j++}. {t}");
        if (_ms.History.Count == 0) _lbHistory.Items.Add("  (none)");
    }

    private void RefreshTree()
    {
        _lbTree.Items.Clear();
        foreach (var line in _ms.Tree.ToDisplayLines())
            _lbTree.Items.Add(line);
    }

    private static GroupBox GB(string t, int x, int y, int w, int h) => new()
        { Text = t, Location = new Point(x,y), Size = new Size(w,h),
          ForeColor = ThemeHelper.TextLo, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
          BackColor = ThemeHelper.PanelBg };

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _uiTimer.Stop(); _simTimer.Stop();
        base.OnFormClosing(e);
    }
}
