using DiscoControlCentre.Helpers;
using DiscoControlCentre.Models;
using DiscoControlCentre.Services;

namespace DiscoControlCentre.Forms;

public class SimulationForm : Form
{
    private readonly GraphService       _gs  = ServiceLocator.Graph;
    private readonly MusicMixerService  _ms  = ServiceLocator.Music;
    private readonly SimulationService  _sim = ServiceLocator.Simulation;

    // ── Controls ──────────────────────────────────────────────────────────────
    private PictureBox _pbGraph   = null!;
    private PictureBox _pbEnergy  = null!;
    private PictureBox _pbFx      = null!;
    private Label      _lblEnergy = null!;
    private Label      _lblMood   = null!;
    private Label      _lblStatus = null!;
    private ListBox    _logBox    = null!;
    private Button     _btnStart  = null!;
    private Button     _btnStop   = null!;
    private Button     _btnBFS    = null!;
    private Button     _btnDFS    = null!;
    private Button     _btnLight  = null!;
    private Button     _btnDrink  = null!;
    private Button     _btnMoney  = null!;
    private Button     _btnVIP    = null!;
    private Label      _lblRev    = null!;
    private System.Windows.Forms.Timer _renderTimer = null!;
    private System.Windows.Forms.Timer _simTimer    = null!;

    // ── Animation state ───────────────────────────────────────────────────────
    private readonly List<CrowdDot>  _dots       = new();
    private readonly List<LightPulse> _pulses    = new();
    private readonly List<(float x, float y, float vx, float vy, float alpha, Color c, string sym)> _particles = new();
    private int[]?   _bfsOrder; int _bfsStep;
    private int[]?   _dfsOrder; int _dfsStep;
    private float    _shakeX, _shakeY;
    private int      _shakeTick;
    private bool     _flash; Color _flashC; int _flashTick;
    private float    _revenue;
    private int      _highlightZone = -1;
    private readonly Random _rng = new();

    record CrowdDot (int ZoneId, float X, float Y, float Vx, float Vy, Color C);
    record LightPulse(float X, float Y, float R, float MaxR, Color C, float Alpha);

    public SimulationForm()
    {
        ThemeHelper.ApplyDarkForm(this);
        Text = "Simulation – Real-Time Club";
        Size = new Size(1060, 760);
        StartPosition = FormStartPosition.CenterScreen;
        BuildUI();
        SeedDots();

        _sim.Log += msg => { if (!IsDisposed) Invoke(() => AddLog(msg)); };
        _sim.EnergyUpdated += _ => { };

        _renderTimer = new System.Windows.Forms.Timer { Interval = 30 };
        _renderTimer.Tick += RenderTick;
        _renderTimer.Start();

        _simTimer = new System.Windows.Forms.Timer { Interval = 1000 };
        _simTimer.Tick += SimTick;
        _simTimer.Start();
    }

    // ── Layout ────────────────────────────────────────────────────────────────
    private void BuildUI()
    {
        var hdr = ThemeHelper.MakeLabel("REAL-TIME SIMULATION", 18f, FontStyle.Bold, ThemeHelper.Gold);
        hdr.Bounds = new Rectangle(18, 8, 560, 34);

        _lblStatus = ThemeHelper.MakeLabel("Stopped", 10f, FontStyle.Bold, ThemeHelper.TextLo);
        _lblStatus.Bounds    = new Rectangle(640, 12, 400, 24);
        _lblStatus.TextAlign = ContentAlignment.MiddleRight;
        _lblStatus.AutoSize  = false;

        // Graph canvas
        _pbGraph = new PictureBox { Bounds = new Rectangle(18, 50, 620, 480), BackColor = ThemeHelper.CardBg };
        _pbGraph.Paint += PaintGraph;

        // Energy strip
        _pbEnergy = new PictureBox { Bounds = new Rectangle(18, 540, 620, 22), BackColor = ThemeHelper.CardBg };
        _pbEnergy.Paint += PaintEnergy;

        _lblEnergy = ThemeHelper.MakeLabel("Energy: 0%", 10f, FontStyle.Bold, ThemeHelper.Cyan);
        _lblEnergy.Bounds = new Rectangle(18, 566, 200, 22);

        _lblMood = ThemeHelper.MakeLabel("Mood: —", 10f, FontStyle.Bold);
        _lblMood.Bounds = new Rectangle(240, 566, 200, 22);

        // Controls
        _btnStart = ThemeHelper.MakeButton("▶ START SIM", ThemeHelper.Green,         148, 42); _btnStart.Bounds = new Rectangle(18,  600, 148, 42);
        _btnStop  = ThemeHelper.MakeButton("■ STOP SIM",  Color.FromArgb(160,30,30), 148, 42); _btnStop.Bounds  = new Rectangle(174, 600, 148, 42);
        _btnBFS   = ThemeHelper.MakeButton("BFS SPREAD",  ThemeHelper.Cyan,          130, 42); _btnBFS.Bounds   = new Rectangle(330, 600, 130, 42);
        _btnDFS   = ThemeHelper.MakeButton("DFS EXPLORE", ThemeHelper.Purple,        130, 42); _btnDFS.Bounds   = new Rectangle(468, 600, 130, 42);
        _btnLight = ThemeHelper.MakeButton("💡 GEN LIGHTS", Color.FromArgb(80,60,0), 140, 42); _btnLight.Bounds = new Rectangle(18,  652, 140, 42);

        // Club action buttons
        var sepA = new Panel { BackColor = ThemeHelper.Gold, Bounds = new Rectangle(18, 700, 620, 1) };

        // Right panel
        var grpR = GB("SIMULATION LOG + EFFECTS", 648, 50, 394, 480);
        _logBox = ThemeHelper.MakeListBox();
        _logBox.Bounds = new Rectangle(6, 18, 381, 455);
        _logBox.HorizontalScrollbar = true;
        grpR.Controls.Add(_logBox);

        // Club actions (right column)
        var lblCa = ThemeHelper.MakeLabel("⚡ CLUB ACTIONS", 10f, FontStyle.Bold, ThemeHelper.Gold);
        lblCa.Bounds = new Rectangle(648, 542, 220, 22);

        _btnDrink = ThemeHelper.MakeButton("🍹 DRINKS",        Color.FromArgb(160, 80,  0), 140, 44); _btnDrink.Bounds = new Rectangle(648, 570, 140, 44); _btnDrink.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        _btnMoney = ThemeHelper.MakeButton("💵 TRANSFER",      Color.FromArgb(0,  130, 50), 140, 44); _btnMoney.Bounds = new Rectangle(798, 570, 140, 44); _btnMoney.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
        _btnVIP   = ThemeHelper.MakeButton("👑 VIP UPGRADE",   Color.FromArgb(120, 30,180), 140, 44); _btnVIP.Bounds   = new Rectangle(648, 624, 140, 44); _btnVIP.Font   = new Font("Segoe UI", 10f, FontStyle.Bold);

        var lblRL = ThemeHelper.MakeLabel("REVENUE:", 9f, FontStyle.Bold, ThemeHelper.TextLo); lblRL.Bounds = new Rectangle(798, 630, 90, 18);
        _lblRev   = ThemeHelper.MakeLabel("£ 0.00", 16f, FontStyle.Bold, ThemeHelper.Gold);   _lblRev.Bounds   = new Rectangle(798, 650, 200, 26);

        // Effect overlay
        _pbFx = new PictureBox { Bounds = new Rectangle(0,0,1060,760), BackColor = Color.Transparent };
        _pbFx.Paint += PaintFx;

        Controls.AddRange(new Control[] {
            hdr, _lblStatus,
            _pbGraph, _pbEnergy, _lblEnergy, _lblMood,
            _btnStart, _btnStop, _btnBFS, _btnDFS, _btnLight, sepA,
            grpR,
            lblCa, _btnDrink, _btnMoney, _btnVIP, lblRL, _lblRev,
            _pbFx
        });

        _btnStart.Click += OnStart;
        _btnStop.Click  += OnStop;
        _btnBFS.Click   += OnBFS;
        _btnDFS.Click   += OnDFS;
        _btnLight.Click += OnGenLights;
        _btnDrink.Click += OnDrinks;
        _btnMoney.Click += OnMoney;
        _btnVIP.Click   += OnVIP;

        _pbFx.BringToFront();
    }

    // ── Seeding ───────────────────────────────────────────────────────────────
    private void SeedDots()
    {
        _dots.Clear();
        foreach (var z in _gs.Graph.GetAllZones())
        {
            int count = Math.Max(1, z.CurrentCrowd / 10);
            for (int i = 0; i < count; i++)
            {
                float angle = (float)_rng.NextDouble() * MathF.PI * 2;
                float r     = (float)_rng.NextDouble() * 28;
                _dots.Add(new CrowdDot(z.Id,
                    z.X + MathF.Cos(angle) * r,
                    z.Y + MathF.Sin(angle) * r,
                    (float)(_rng.NextDouble() - 0.5) * 0.8f,
                    (float)(_rng.NextDouble() - 0.5) * 0.8f,
                    ThemeHelper.LerpColor(ThemeHelper.Cyan, ThemeHelper.Pink, (float)_rng.NextDouble())));
            }
        }
    }

    // ── Timers ────────────────────────────────────────────────────────────────
    private void RenderTick(object? s, EventArgs e)
    {
        MoveDots();
        MovePulses();
        MoveParticles();
        if (_shakeTick > 0) { _shakeX = (_rng.NextSingle() - 0.5f) * 5f; _shakeY = (_rng.NextSingle() - 0.5f) * 5f; _shakeTick--; }
        else { _shakeX = 0; _shakeY = 0; }
        if (_flash && --_flashTick <= 0) _flash = false;

        // BFS step highlight
        if (_bfsOrder != null && _bfsStep < _bfsOrder.Length) { _highlightZone = _bfsOrder[_bfsStep++]; if (_bfsStep >= _bfsOrder.Length) { _bfsOrder = null; _highlightZone = -1; } }
        if (_dfsOrder != null && _dfsStep < _dfsOrder.Length) { _highlightZone = _dfsOrder[_dfsStep++]; if (_dfsStep >= _dfsOrder.Length) { _dfsOrder = null; _highlightZone = -1; } }

        _pbGraph.Invalidate();
        _pbEnergy.Invalidate();
        _pbFx.Invalidate();
        UpdateLabels();
    }

    private void SimTick(object? s, EventArgs e)
    {
        _sim.Tick();
        // Trigger screen shake on drop
        if (_ms.CurrentMood == Mood.Drop && _rng.Next(4) == 0) _shakeTick = 6;
        // Occasionally spawn light pulses
        if (_rng.Next(5) == 0)
        {
            var zones = _gs.Graph.GetAllZones();
            if (zones.Count > 0)
            {
                var z = zones[_rng.Next(zones.Count)];
                _pulses.Add(new LightPulse(z.X, z.Y, 10, 70, z.LightColor, 1.0f));
            }
        }
    }

    // ── Animation helpers ─────────────────────────────────────────────────────
    private void MoveDots()
    {
        var zones = _gs.Graph.Zones;
        for (int i = 0; i < _dots.Count; i++)
        {
            var d = _dots[i];
            if (!zones.TryGetValue(d.ZoneId, out var z)) continue;
            float nx = d.X + d.Vx, ny = d.Y + d.Vy;
            float dx = nx - z.X, dy = ny - z.Y;
            if (MathF.Sqrt(dx*dx + dy*dy) > 32) { nx = d.X - d.Vx; ny = d.Y - d.Vy; }
            float jx = (float)(_rng.NextDouble() - 0.5) * 0.3f;
            float jy = (float)(_rng.NextDouble() - 0.5) * 0.3f;
            _dots[i] = d with { X = nx, Y = ny, Vx = Math.Clamp(d.Vx + jx, -1.2f, 1.2f), Vy = Math.Clamp(d.Vy + jy, -1.2f, 1.2f) };
        }
    }

    private void MovePulses()
    {
        for (int i = _pulses.Count - 1; i >= 0; i--)
        {
            var p = _pulses[i];
            _pulses[i] = p with { R = p.R + 2.5f, Alpha = p.Alpha - 0.04f };
            if (_pulses[i].Alpha <= 0 || _pulses[i].R >= _pulses[i].MaxR) _pulses.RemoveAt(i);
        }
    }

    private void MoveParticles()
    {
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            _particles[i] = (p.x + p.vx, p.y + p.vy, p.vx * 0.97f, p.vy + 0.08f, p.alpha - 0.018f, p.c, p.sym);
            if (_particles[i].alpha <= 0) _particles.RemoveAt(i);
        }
    }

    // ── Paint ─────────────────────────────────────────────────────────────────
    private void PaintGraph(object? s, PaintEventArgs e)
    {
        var g  = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int W = _pbGraph.Width, H = _pbGraph.Height;

        // Mood background
        Color bgMood = _ms.CurrentMood switch
        {
            Mood.Chill   => Color.FromArgb(0,  15, 40),
            Mood.BuildUp => Color.FromArgb(25,  0, 50),
            Mood.Peak    => Color.FromArgb(50,  0, 20),
            Mood.Drop    => Color.FromArgb(50, 25,  0),
            _            => ThemeHelper.CardBg
        };
        using var bgBr = new System.Drawing.Drawing2D.LinearGradientBrush(
            new Rectangle(0,0,W,H), ThemeHelper.CardBg, bgMood, 90f);
        g.FillRectangle(bgBr, 0, 0, W, H);

        float sx = _shakeX, sy = _shakeY;
        g.TranslateTransform(sx, sy);

        // Draw edges
        foreach (var edge in _gs.Graph.GetAllEdges())
        {
            var from = _gs.Graph.GetZone(edge.FromId);
            var to   = _gs.Graph.GetZone(edge.ToId);
            if (from is null || to is null) continue;
            int alpha = (int)(60 + edge.Weight * 100);
            using var pen = new Pen(Color.FromArgb(Math.Clamp(alpha, 0, 220), ThemeHelper.Purple), 1.5f);
            g.DrawLine(pen, from.X, from.Y, to.X, to.Y);
            // Weight label
            float mx = (from.X + to.X) / 2, my = (from.Y + to.Y) / 2;
            using var wf = new Font("Segoe UI", 7f);
            g.DrawString($"{edge.Weight:F1}", wf, new SolidBrush(Color.FromArgb(130, ThemeHelper.TextLo)), mx, my);
        }

        // Draw light pulses
        foreach (var p in _pulses)
        {
            int a = (int)(p.Alpha * 80);
            if (a < 5) continue;
            g.DrawEllipse(new Pen(Color.FromArgb(a, p.C), 2f), p.X - p.R, p.Y - p.R, p.R * 2, p.R * 2);
        }

        // Draw crowd dots
        foreach (var d in _dots)
        {
            g.FillEllipse(new SolidBrush(Color.FromArgb(200, d.C)), d.X - 3, d.Y - 3, 6, 6);
        }

        // Draw zones
        foreach (var z in _gs.Graph.GetAllZones())
        {
            bool isHL = z.Id == _highlightZone;
            float r   = z.PulseRadius;
            Color lc  = z.LightColor == Color.DimGray ? ThemeHelper.Purple : z.LightColor;
            float intensity = _ms.Intensity;

            // Glow rings
            for (int gi = 3; gi >= 1; gi--)
            {
                float gr = r + gi * 12 * intensity;
                int   ga = (int)(40 / gi * intensity);
                g.FillEllipse(new SolidBrush(Color.FromArgb(ga, lc)), z.X - gr, z.Y - gr, gr*2, gr*2);
            }

            // Zone body
            Color bodyColor = isHL ? Color.White : ThemeHelper.LerpColor(ThemeHelper.PanelBg, lc, 0.5f + intensity * 0.4f);
            g.FillEllipse(new SolidBrush(bodyColor), z.X - r, z.Y - r, r*2, r*2);

            // Strobe effect
            bool strobe = _sim.Lights.Any(l => l.ZoneId == z.Id && l.Strobe);
            if (strobe)
            {
                int sa = _rng.Next(100, 200);
                g.FillEllipse(new SolidBrush(Color.FromArgb(sa, Color.White)), z.X - r, z.Y - r, r*2, r*2);
            }

            // Border
            using var pen = new Pen(isHL ? Color.White : lc, isHL ? 3f : 1.5f);
            g.DrawEllipse(pen, z.X - r, z.Y - r, r*2, r*2);

            // Zone label
            using var nameFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
            var sz  = g.MeasureString(z.Name, nameFont);
            g.DrawString(z.Name, nameFont, Brushes.White, z.X - sz.Width/2, z.Y - sz.Height/2 - 2);

            string crowd = $"{z.CurrentCrowd}/{z.Capacity}";
            using var infoFont = new Font("Segoe UI", 6.5f);
            var isz = g.MeasureString(crowd, infoFont);
            g.DrawString(crowd, infoFont, new SolidBrush(ThemeHelper.TextLo), z.X - isz.Width/2, z.Y + r + 3);

            // Energy bar under zone
            float bw = r * 2;
            float bh = 4;
            float bx = z.X - r, by = z.Y + r + 14;
            g.FillRectangle(new SolidBrush(ThemeHelper.CardBg), bx, by, bw, bh);
            g.FillRectangle(new SolidBrush(ThemeHelper.EnergyColor(z.Energy)), bx, by, bw * z.Energy / 100f, bh);
        }

        g.ResetTransform();
    }

    private void PaintEnergy(object? s, PaintEventArgs e)
    {
        var g = e.Graphics;
        int W = _pbEnergy.Width, H = _pbEnergy.Height;
        float energy = _sim.GlobalEnergy;
        g.FillRectangle(new SolidBrush(ThemeHelper.CardBg), 0, 0, W, H);
        int fw = (int)(W * energy / 100f);
        if (fw > 2)
        {
            using var br = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Rectangle(0,0,fw,H), ThemeHelper.EnergyLow, ThemeHelper.EnergyColor(energy),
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
            int a = (int)(_flashTick / 14f * 140);
            g.FillRectangle(new SolidBrush(Color.FromArgb(a, _flashC)), ClientRectangle);
        }
        using var f = new Font("Segoe UI", 16f, FontStyle.Bold);
        foreach (var (x, y, _, _, alpha, c, sym) in _particles)
        {
            int a = (int)(alpha * 255); if (a < 5) continue;
            g.DrawString(sym, f, new SolidBrush(Color.FromArgb(a, c)), x, y);
        }
    }

    // ── Button handlers ───────────────────────────────────────────────────────
    private void OnStart(object? s, EventArgs e)
    {
        _sim.Start(); SeedDots();
        Flash(ThemeHelper.Green); SoundService.PlayBuildUpTone();
        _lblStatus.Text = "Simulation RUNNING"; _lblStatus.ForeColor = ThemeHelper.Green;
    }

    private void OnStop(object? s, EventArgs e)
    {
        _sim.Stop();
        Flash(Color.Red); SoundService.PlayAlertTone();
        _lblStatus.Text = "Simulation STOPPED"; _lblStatus.ForeColor = ThemeHelper.Pink;
    }

    private void OnBFS(object? s, EventArgs e)
    {
        var zones = _gs.Graph.GetAllZones();
        if (zones.Count == 0) return;
        var ids = _gs.RunBFS(zones[0].Id);
        _bfsOrder = ids.ToArray(); _bfsStep = 0;
        AddLog("BFS: " + string.Join(" → ", ids.Select(id => _gs.Graph.GetZone(id)?.Name ?? $"#{id}")));
        Flash(ThemeHelper.Cyan); SoundService.PlayBuildUpTone();
        _gs.SpreadCrowd(zones[0].Id, 0.05f);
    }

    private void OnDFS(object? s, EventArgs e)
    {
        var zones = _gs.Graph.GetAllZones();
        if (zones.Count == 0) return;
        var ids = _gs.RunDFS(zones[0].Id);
        _dfsOrder = ids.ToArray(); _dfsStep = 0;
        AddLog("DFS: " + string.Join(" → ", ids.Select(id => _gs.Graph.GetZone(id)?.Name ?? $"#{id}")));
        Flash(ThemeHelper.Purple); SoundService.PlayPeakTone();
    }

    private void OnGenLights(object? s, EventArgs e)
    {
        Color[] palette = { Color.Magenta, Color.Cyan, Color.Gold, Color.OrangeRed };
        var seqs = AlgorithmService.GenerateLightingSequences(palette, 3, 24);
        AddLog($"Generated {seqs.Count} lighting sequences (recursive backtracking)");

        // Apply first sequence to zones
        var zones = _gs.Graph.GetAllZones();
        for (int i = 0; i < Math.Min(zones.Count, seqs[0].Length); i++)
        {
            zones[i].LightColor = seqs[0][i];
            _pulses.Add(new LightPulse(zones[i].X, zones[i].Y, 15, 65, seqs[0][i], 0.9f));
        }
        Flash(Color.Magenta); SoundService.PlayPeakTone();
        _lblStatus.Text = $"Generated {seqs.Count} light sequences!"; _lblStatus.ForeColor = ThemeHelper.Pink;
    }

    // ── Club action buttons ───────────────────────────────────────────────────
    private void OnDrinks(object? s, EventArgs e)
    {
        Burst(Color.Goldenrod, 25, "🍹");
        float bill = 7.5f * _rng.Next(5, 15);
        _revenue += bill; _lblRev.Text = $"£ {_revenue:F2}";
        var zones = _gs.Graph.GetAllZones();
        if (zones.Count > 0) zones[_rng.Next(zones.Count)].Energy = Math.Min(100, zones[0].Energy + 20);
        AddLog($"🍹 Drinks ordered! +£{bill:F2} revenue | Zone energy boosted");
        Flash(Color.Goldenrod); SoundService.PlayDrinkSound();
        _lblStatus.Text = $"Drinks served! +£{bill:F2}"; _lblStatus.ForeColor = ThemeHelper.Gold;
    }

    private void OnMoney(object? s, EventArgs e)
    {
        string[] syms = { "$", "£", "€", "$$", "£££" };
        for (int i = 0; i < 40; i++)
        {
            float angle = (float)_rng.NextDouble() * MathF.PI * 2;
            float spd   = 2f + (float)_rng.NextDouble() * 4f;
            _particles.Add((Width/2f, Height/2f, MathF.Cos(angle)*spd, MathF.Sin(angle)*spd - 2, 1f,
                ThemeHelper.Green, syms[_rng.Next(syms.Length)]));
        }
        float amt = 800f + (float)_rng.NextDouble() * 9200f;
        _revenue += amt; _lblRev.Text = $"£ {_revenue:F2}";
        AddLog($"💵 Money Transfer: +£{amt:F2} received! Total: £{_revenue:F2}");
        Flash(ThemeHelper.Green); SoundService.PlayCashSound();
        _lblStatus.Text = $"Transfer: +£{amt:F2}!"; _lblStatus.ForeColor = ThemeHelper.Green;
        _shakeTick = 4;
    }

    private void OnVIP(object? s, EventArgs e)
    {
        Burst(ThemeHelper.Purple, 30, "★");
        float fee = 200f + (float)_rng.NextDouble() * 1300f;
        _revenue += fee; _lblRev.Text = $"£ {_revenue:F2}";
        var vip = _gs.Graph.GetAllZones().FirstOrDefault(z => z.Name.Contains("VIP"));
        if (vip != null) { vip.Energy = 100; _pulses.Add(new LightPulse(vip.X, vip.Y, 20, 80, ThemeHelper.Gold, 1f)); }
        AddLog($"👑 VIP Upgrade! +£{fee:F2} | VIP zone maxed");
        Flash(ThemeHelper.Purple); SoundService.PlayVIPSound();
        _lblStatus.Text = $"VIP Upgraded! +£{fee:F2}"; _lblStatus.ForeColor = ThemeHelper.Purple;
        _shakeTick = 3;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private void Burst(Color c, int n, string sym)
    {
        for (int i = 0; i < n; i++)
        {
            float angle = (float)_rng.NextDouble() * MathF.PI * 2;
            float spd   = 1.5f + (float)_rng.NextDouble() * 3.5f;
            _particles.Add((_pbGraph.Width/2f, _pbGraph.Height/2f,
                MathF.Cos(angle)*spd, MathF.Sin(angle)*spd - 1.5f, 1f, c, sym));
        }
    }

    private void Flash(Color c) { _flashC = c; _flash = true; _flashTick = 14; }

    private void AddLog(string msg)
    {
        _logBox.Items.Insert(0, msg);
        if (_logBox.Items.Count > 300) _logBox.Items.RemoveAt(_logBox.Items.Count - 1);
    }

    private void UpdateLabels()
    {
        float e = _sim.GlobalEnergy;
        _lblEnergy.Text      = $"Energy: {(int)e}%";
        _lblEnergy.ForeColor = ThemeHelper.EnergyColor(e);
        _lblMood.Text        = $"Mood: {_ms.CurrentMood}";
        _lblMood.ForeColor   = _ms.CurrentMood switch
        {
            Mood.Chill   => ThemeHelper.Cyan,
            Mood.BuildUp => ThemeHelper.Purple,
            Mood.Peak    => ThemeHelper.Pink,
            Mood.Drop    => ThemeHelper.Gold,
            _            => ThemeHelper.TextHi
        };
    }

    private static GroupBox GB(string t, int x, int y, int w, int h) => new()
        { Text = t, Location = new Point(x,y), Size = new Size(w,h),
          ForeColor = ThemeHelper.TextLo, Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
          BackColor = ThemeHelper.PanelBg };

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _renderTimer.Stop(); _simTimer.Stop();
        base.OnFormClosing(e);
    }
}
