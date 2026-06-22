using DiscoControlCentre.Helpers;
using DiscoControlCentre.Models;
using DiscoControlCentre.Services;

namespace DiscoControlCentre.Forms;

public class MainForm : Form
{
    // ─── Controls ─────────────────────────────────────────────────────────────
    private Label     _lblTitle = null!;
    private Label     _lblSubtitle = null!;
    private PictureBox _pbEnergy = null!;
    private Label     _lblEnergyVal = null!;
    private Label     _lblMood = null!;
    private Label     _lblTrack = null!;
    private Button    _btnZones = null!;
    private Button    _btnMusic = null!;
    private Button    _btnSim = null!;
    private ListBox   _logBox = null!;
    private Label     _lblClock = null!;
    private System.Windows.Forms.Timer _uiTimer = null!;

    // ─── Animation state ──────────────────────────────────────────────────────
    private float _energyDisplay;
    private float _pulsePhase;
    private int   _bgHue;

    public MainForm()
    {
        BuildUI();
        WireEvents();
        _uiTimer.Start();
        RefreshStats();
    }

    // ─── Build UI ─────────────────────────────────────────────────────────────
    private void BuildUI()
    {
        ThemeHelper.ApplyDarkForm(this);
        Text          = "Disco Control Centre";
        Size          = new Size(860, 680);
        MinimumSize   = new Size(860, 680);
        StartPosition = FormStartPosition.CenterScreen;

        // ── Title ──────────────────────────────────────────────────────────────
        _lblTitle = new Label
        {
            Text      = "DISCO CONTROL CENTRE",
            Font      = new Font("Segoe UI", 22f, FontStyle.Bold),
            ForeColor = ThemeHelper.Cyan,
            AutoSize  = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Dock      = DockStyle.None,
            Bounds    = new Rectangle(0, 12, 860, 44),
            BackColor = Color.Transparent
        };

        _lblSubtitle = ThemeHelper.MakeLabel("Smart Club Simulation System  ◆  Data Structures & Algorithms", 10f, FontStyle.Italic, ThemeHelper.TextLo);
        _lblSubtitle.AutoSize  = false;
        _lblSubtitle.TextAlign = ContentAlignment.MiddleCenter;
        _lblSubtitle.Bounds    = new Rectangle(0, 58, 860, 22);

        // ── Separator ─────────────────────────────────────────────────────────
        var sep1 = new Panel { BackColor = ThemeHelper.Purple, Bounds = new Rectangle(30, 86, 800, 2) };

        // ── Energy section ────────────────────────────────────────────────────
        var lblEnergyTitle = ThemeHelper.MakeLabel("CLUB ENERGY", 9f, FontStyle.Bold, ThemeHelper.TextLo);
        lblEnergyTitle.Bounds = new Rectangle(30, 98, 140, 20);

        _pbEnergy = new PictureBox
        {
            Bounds    = new Rectangle(30, 122, 800, 32),
            BackColor = ThemeHelper.CardBg
        };
        _pbEnergy.Paint += OnEnergyPaint;

        _lblEnergyVal = ThemeHelper.MakeLabel("0%", 11f, FontStyle.Bold, ThemeHelper.Cyan);
        _lblEnergyVal.Bounds = new Rectangle(30, 160, 80, 22);

        _lblMood = ThemeHelper.MakeLabel("Mood: —", 10f, FontStyle.Bold);
        _lblMood.Bounds = new Rectangle(120, 160, 200, 22);

        _lblTrack = ThemeHelper.MakeLabel("Track: —", 9.5f, FontStyle.Regular, ThemeHelper.TextLo);
        _lblTrack.Bounds = new Rectangle(340, 160, 420, 22);

        // ── Animated disco orb ────────────────────────────────────────────────
        var pbOrb = new PictureBox { Bounds = new Rectangle(30, 190, 800, 130), BackColor = Color.Transparent };
        pbOrb.Paint += OnOrbPaint;

        var sep2 = new Panel { BackColor = ThemeHelper.Purple, Bounds = new Rectangle(30, 328, 800, 2) };

        // ── Navigation buttons ────────────────────────────────────────────────
        var lblNav = ThemeHelper.MakeLabel("NAVIGATION", 9f, FontStyle.Bold, ThemeHelper.TextLo);
        lblNav.Bounds = new Rectangle(30, 340, 140, 20);

        _btnZones = ThemeHelper.MakeButton("ZONES & GRAPH", ThemeHelper.Purple, 200, 55);
        _btnZones.Bounds = new Rectangle(80, 368, 200, 55);
        _btnZones.Font   = new Font("Segoe UI", 11f, FontStyle.Bold);

        _btnMusic = ThemeHelper.MakeButton("MUSIC MIXER", Color.FromArgb(180, 40, 120), 200, 55);
        _btnMusic.Bounds = new Rectangle(330, 368, 200, 55);
        _btnMusic.Font   = new Font("Segoe UI", 11f, FontStyle.Bold);

        _btnSim = ThemeHelper.MakeButton("SIMULATION", Color.FromArgb(180, 80, 0), 200, 55);
        _btnSim.Bounds = new Rectangle(580, 368, 200, 55);
        _btnSim.Font   = new Font("Segoe UI", 11f, FontStyle.Bold);

        var sep3 = new Panel { BackColor = ThemeHelper.Purple, Bounds = new Rectangle(30, 438, 800, 2) };

        // ── Live log ──────────────────────────────────────────────────────────
        var lblLog = ThemeHelper.MakeLabel("LIVE SYSTEM LOG", 9f, FontStyle.Bold, ThemeHelper.TextLo);
        lblLog.Bounds = new Rectangle(30, 448, 180, 20);

        _logBox = ThemeHelper.MakeListBox();
        _logBox.Bounds      = new Rectangle(30, 472, 800, 148);
        _logBox.HorizontalScrollbar = true;

        // ── Clock ─────────────────────────────────────────────────────────────
        _lblClock = ThemeHelper.MakeLabel("00:00:00", 10f, FontStyle.Bold, ThemeHelper.Gold);
        _lblClock.Bounds    = new Rectangle(700, 448, 130, 20);
        _lblClock.TextAlign = ContentAlignment.MiddleRight;
        _lblClock.AutoSize  = false;

        // ── Timer ─────────────────────────────────────────────────────────────
        _uiTimer = new System.Windows.Forms.Timer { Interval = 1000 };

        // ── Add controls ──────────────────────────────────────────────────────
        Controls.AddRange(new Control[] {
            _lblTitle, _lblSubtitle, sep1,
            lblEnergyTitle, _pbEnergy, _lblEnergyVal, _lblMood, _lblTrack,
            pbOrb, sep2,
            lblNav, _btnZones, _btnMusic, _btnSim, sep3,
            lblLog, _logBox, _lblClock
        });
    }

    // ─── Events ───────────────────────────────────────────────────────────────
    private void WireEvents()
    {
        _btnZones.Click += (_, _) => OpenForm(new ZonesForm());
        _btnMusic.Click += (_, _) => OpenForm(new MusicMixerForm());
        _btnSim.Click   += (_, _) => OpenForm(new SimulationForm());
        _uiTimer.Tick   += OnTick;

        ServiceLocator.Simulation.Log           += AddLog;
        ServiceLocator.Simulation.EnergyUpdated += e => _energyDisplay = e;

        ServiceLocator.Music.TrackChanged += t =>
        {
            Action fn = t.Mood switch
            {
                Mood.Chill   => SoundService.PlayChillTone,
                Mood.BuildUp => SoundService.PlayBuildUpTone,
                Mood.Peak    => SoundService.PlayPeakTone,
                Mood.Drop    => SoundService.PlayDropTone,
                _            => SoundService.PlayChillTone
            };
            fn();
        };
    }

    private void OpenForm(Form f)
    {
        f.StartPosition = FormStartPosition.CenterScreen;
        f.Show();
    }

    private void OnTick(object? s, EventArgs e)
    {
        _lblClock.Text = DateTime.Now.ToString("HH:mm:ss");
        _pulsePhase   += 0.1f;
        _bgHue         = (_bgHue + 1) % 360;
        RefreshStats();
        Invalidate(false);
        _pbEnergy.Invalidate();
        foreach (Control c in Controls) if (c is PictureBox pb) pb.Invalidate();
    }

    private void RefreshStats()
    {
        var music = ServiceLocator.Music;
        string mood = music.CurrentMood.ToString().ToUpper();

        _lblMood.ForeColor = music.CurrentMood switch
        {
            Mood.Chill   => ThemeHelper.Cyan,
            Mood.BuildUp => ThemeHelper.Purple,
            Mood.Peak    => ThemeHelper.Pink,
            Mood.Drop    => ThemeHelper.Gold,
            _            => ThemeHelper.TextHi
        };
        _lblMood.Text      = $"Mood: {mood}";
        _lblTrack.Text     = music.Current is null ? "Track: —" :
            $"Track: {music.Current.Title}  ♦  {music.Current.Artist}  ♦  {music.Current.BPM} BPM";
        _lblEnergyVal.Text = $"{(int)_energyDisplay}%";
        _lblEnergyVal.ForeColor = ThemeHelper.EnergyColor(_energyDisplay);
    }

    private void AddLog(string msg)
    {
        if (InvokeRequired) { Invoke(() => AddLog(msg)); return; }
        _logBox.Items.Insert(0, msg);
        if (_logBox.Items.Count > 200) _logBox.Items.RemoveAt(_logBox.Items.Count - 1);
    }

    // ─── Energy bar paint ────────────────────────────────────────────────────
    private void OnEnergyPaint(object? s, PaintEventArgs e)
    {
        var g = e.Graphics;
        var pb = (PictureBox)s!;
        int w  = pb.Width;
        int h  = pb.Height;
        int fw = (int)(w * _energyDisplay / 100f);

        // Background
        g.FillRectangle(new SolidBrush(ThemeHelper.CardBg), 0, 0, w, h);

        if (fw > 0)
        {
            Color c1 = ThemeHelper.EnergyLow;
            Color c2 = ThemeHelper.EnergyColor(_energyDisplay);
            using var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Rectangle(0, 0, fw, h), c1, c2,
                System.Drawing.Drawing2D.LinearGradientMode.Horizontal);
            g.FillRectangle(brush, 0, 0, fw, h);
        }

        // Border
        g.DrawRectangle(new Pen(ThemeHelper.Purple, 1f), 0, 0, w - 1, h - 1);

        // Tick marks every 10%
        for (int i = 10; i < 100; i += 10)
        {
            int x = (int)(w * i / 100f);
            g.DrawLine(new Pen(Color.FromArgb(60, 255, 255, 255)), x, 0, x, h);
        }
    }

    // ─── Animated orb / light pulse ──────────────────────────────────────────
    private void OnOrbPaint(object? s, PaintEventArgs e)
    {
        var g  = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var pb = (PictureBox)s!;
        int w  = pb.Width;
        int h  = pb.Height;

        // Background gradient
        float energyT = _energyDisplay / 100f;
        Color bgA = ThemeHelper.DarkBg;
        Color bgB = ThemeHelper.LerpColor(Color.FromArgb(20, 0, 40), Color.FromArgb(60, 0, 0), energyT);
        using var bgBrush = new System.Drawing.Drawing2D.LinearGradientBrush(
            new Rectangle(0, 0, w, h), bgA, bgB,
            System.Drawing.Drawing2D.LinearGradientMode.Vertical);
        g.FillRectangle(bgBrush, 0, 0, w, h);

        // Draw pulsing orbs for each zone
        var zones = ServiceLocator.Graph.Graph.GetAllZones();
        float cx = w / 2f;
        float orbY = h / 2f;
        float spread = w / (zones.Count + 1f);

        for (int i = 0; i < zones.Count; i++)
        {
            var z     = zones[i];
            float ox  = spread * (i + 1);
            float phase = _pulsePhase + i * 1.2f;
            float pulse = 18f + MathF.Sin(phase) * 8f * ServiceLocator.Music.Intensity;
            float r   = pulse;

            Color lc  = z.LightColor == Color.DimGray ? ThemeHelper.Purple : z.LightColor;
            float alpha = 0.4f + 0.5f * MathF.Sin(phase + 0.3f) * ServiceLocator.Music.Intensity;

            // Glow layers
            for (int g2 = 3; g2 >= 1; g2--)
            {
                float gr  = r * (1 + g2 * 0.6f);
                int   ga  = (int)(alpha * 255 / (g2 + 1));
                using var glowBrush = new SolidBrush(Color.FromArgb(ga, lc));
                g.FillEllipse(glowBrush, ox - gr, orbY - gr, gr * 2, gr * 2);
            }

            // Core
            using var coreBrush = new SolidBrush(Color.FromArgb((int)(alpha * 255), lc));
            g.FillEllipse(coreBrush, ox - r, orbY - r, r * 2, r * 2);

            // Zone label
            string label = z.Name.Split(' ')[0];
            using var font = new Font("Segoe UI", 7f, FontStyle.Bold);
            var size = g.MeasureString(label, font);
            g.DrawString(label, font, Brushes.White, ox - size.Width / 2, orbY + r + 3);
        }

        // Energy label
        string eStr = $"Energy: {(int)_energyDisplay}%";
        using var eFont = new Font("Segoe UI", 9f, FontStyle.Bold);
        g.DrawString(eStr, eFont, new SolidBrush(ThemeHelper.EnergyColor(_energyDisplay)),
            w - 110, 8);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        ServiceLocator.Simulation.Stop();
        _uiTimer.Stop();
        base.OnFormClosing(e);
    }
}
