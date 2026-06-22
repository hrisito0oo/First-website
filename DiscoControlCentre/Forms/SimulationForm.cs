using DiscoControlCentre.Helpers;
using DiscoControlCentre.Models;
using DiscoControlCentre.Services;

namespace DiscoControlCentre.Forms;

public class SimulationForm : Form
{
    private readonly GraphService      _gs  = ServiceLocator.Graph;
    private readonly MusicMixerService _ms  = ServiceLocator.Music;
    private readonly SimulationService _sim = ServiceLocator.Simulation;

    // ─── Controls ─────────────────────────────────────────────────────────────
    private PictureBox _pbGraph   = null!;
    private PictureBox _pbEnergy  = null!;
    private ListBox    _lbLog     = null!;
    private Label      _lblEnergy = null!;
    private Label      _lblMood   = null!;
    private Label      _lblTrack  = null!;
    private Label      _lblStatus = null!;
    private Button     _btnStart  = null!;
    private Button     _btnStop   = null!;
    private Button     _btnBFS    = null!;
    private Button     _btnDFS    = null!;
    private Button     _btnLight  = null!;
    private Button     _btnCombos = null!;
    private System.Windows.Forms.Timer _drawTimer = null!;
    private System.Windows.Forms.Timer _simTimer  = null!;

    // ─── Animation state ─────────────────────────────────────────────────────
    private readonly List<Particle> _particles = new();
    private readonly Random         _rng       = new();
    private float  _globalPulse;
    private int    _shakeX, _shakeY;
    private float  _shakeDecay;
    private List<int> _bfsHighlight  = new();
    private List<int> _dfsHighlight  = new();
    private float   _highlightFade;
    private bool    _showLightSeqs;
    private List<Color[]> _lightSeqs = new();
    private int     _lightSeqIdx;

    public SimulationForm()
    {
        BuildUI();
        SeedParticles();
        _drawTimer.Start();
        _simTimer.Start();
        _sim.Log           += AddLog;
        _sim.EnergyUpdated += OnEnergyUpdated;
    }

    // ─── Build UI ─────────────────────────────────────────────────────────────
    private void BuildUI()
    {
        ThemeHelper.ApplyDarkForm(this);
        Text          = "Simulation – Live Club View";
        Size          = new Size(1100, 750);
        StartPosition = FormStartPosition.CenterScreen;

        // ── Title ────────────────────────────────────────────────────────────
        var lbl = ThemeHelper.MakeLabel("LIVE SIMULATION ENGINE", 16f, FontStyle.Bold, ThemeHelper.Cyan);
        lbl.Bounds = new Rectangle(10, 6, 700, 30);

        _lblStatus = ThemeHelper.MakeLabel("● STOPPED", 10f, FontStyle.Bold, Color.OrangeRed);
        _lblStatus.Bounds = new Rectangle(10, 38, 200, 22);

        _lblMood = ThemeHelper.MakeLabel("Mood: CHILL", 10f, FontStyle.Bold, ThemeHelper.Cyan);
        _lblMood.Bounds = new Rectangle(160, 38, 180, 22);

        _lblTrack = ThemeHelper.MakeLabel("Track: —", 9.5f, FontStyle.Regular, ThemeHelper.TextLo);
        _lblTrack.Bounds = new Rectangle(350, 38, 400, 22);

        // ── Graph PictureBox ─────────────────────────────────────────────────
        _pbGraph = new PictureBox { Bounds = new Rectangle(10, 66, 680, 530), BackColor = ThemeHelper.DarkBg };
        _pbGraph.Paint += OnGraphPaint;

        // ── Right panel ──────────────────────────────────────────────────────
        // Control buttons
        _btnStart  = ThemeHelper.MakeButton("▶ START SIM",  ThemeHelper.Green,   150, 40);
        _btnStop   = ThemeHelper.MakeButton("■ STOP SIM",   Color.FromArgb(180,30,30), 150, 40);
        _btnBFS    = ThemeHelper.MakeButton("RUN BFS",      ThemeHelper.Cyan,    150, 34);
        _btnDFS    = ThemeHelper.MakeButton("RUN DFS",      ThemeHelper.Purple,  150, 34);
        _btnLight  = ThemeHelper.MakeButton("LIGHT SEQS",   ThemeHelper.Gold,    150, 34);
        _btnCombos = ThemeHelper.MakeButton("SHOW COMBOS",  ThemeHelper.Pink,    150, 34);

        _btnStart.Bounds  = new Rectangle(704, 66,  150, 40);
        _btnStop.Bounds   = new Rectangle(862, 66,  150, 40);
        _btnBFS.Bounds    = new Rectangle(704, 114, 150, 34);
        _btnDFS.Bounds    = new Rectangle(862, 114, 150, 34);
        _btnLight.Bounds  = new Rectangle(704, 156, 150, 34);
        _btnCombos.Bounds = new Rectangle(862, 156, 150, 34);

        // Energy display
        var lEnergy = ThemeHelper.MakeLabel("CLUB ENERGY", 9f, FontStyle.Bold, ThemeHelper.TextLo);
        lEnergy.Bounds = new Rectangle(704, 202, 160, 18);
        _lblEnergy = ThemeHelper.MakeLabel("0%", 22f, FontStyle.Bold, ThemeHelper.EnergyLow);
        _lblEnergy.Bounds = new Rectangle(704, 220, 160, 46);

        _pbEnergy = new PictureBox { Bounds = new Rectangle(704, 270, 308, 22), BackColor = ThemeHelper.CardBg };
        _pbEnergy.Paint += OnEnergyPaint;

        // Collections info panel
        var pInfo = new Panel { Bounds = new Rectangle(704, 300, 308, 130), BackColor = ThemeHelper.PanelBg };
        var lInfo = ThemeHelper.MakeLabel("LIVE COLLECTIONS", 8.5f, FontStyle.Bold, ThemeHelper.TextLo);
        lInfo.Location = new Point(6, 4);
        var lbInfo = ThemeHelper.MakeListBox();
        lbInfo.Bounds = new Rectangle(4, 22, 298, 100);
        lbInfo.Name   = "lbInfo";
        lbInfo.Font   = new Font("Consolas", 7.5f);
        pInfo.Controls.AddRange(new Control[] { lInfo, lbInfo });

        // ── Log ──────────────────────────────────────────────────────────────
        var lLog = ThemeHelper.MakeLabel("SIMULATION LOG", 8.5f, FontStyle.Bold, ThemeHelper.TextLo);
        lLog.Bounds = new Rectangle(704, 440, 200, 18);
        _lbLog = ThemeHelper.MakeListBox();
        _lbLog.Bounds = new Rectangle(704, 460, 380, 140);
        _lbLog.HorizontalScrollbar = true;

        // ── Legend ───────────────────────────────────────────────────────────
        var pLeg = new Panel { Bounds = new Rectangle(10, 602, 680, 48), BackColor = ThemeHelper.PanelBg };
        string legText = "●=Zone  ──=Edge  ◆=Crowd Particle  (size=density  glow=energy  color=mood)  |  Screen shake on Peak/Drop";
        var lLeg = ThemeHelper.MakeLabel(legText, 8f, FontStyle.Italic, ThemeHelper.TextLo);
        lLeg.Location = new Point(6, 14);
        pLeg.Controls.Add(lLeg);

        // ── Timers ───────────────────────────────────────────────────────────
        _drawTimer = new System.Windows.Forms.Timer { Interval = 50 };   // 20 FPS
        _simTimer  = new System.Windows.Forms.Timer { Interval = 1000 };  // 1 Hz

        _drawTimer.Tick += OnDraw;
        _simTimer.Tick  += OnSimTick;

        // ── Wire buttons ─────────────────────────────────────────────────────
        _btnStart.Click  += (_, _) => { _sim.Start(); UpdateStatus(); };
        _btnStop.Click   += (_, _) => { _sim.Stop();  UpdateStatus(); };
        _btnBFS.Click    += OnBFS;
        _btnDFS.Click    += OnDFS;
        _btnLight.Click  += OnLightSeqs;
        _btnCombos.Click += OnCombos;

        Controls.AddRange(new Control[] {
            lbl, _lblStatus, _lblMood, _lblTrack,
            _pbGraph, _btnStart, _btnStop, _btnBFS, _btnDFS, _btnLight, _btnCombos,
            lEnergy, _lblEnergy, _pbEnergy, pInfo,
            lLog, _lbLog, pLeg
        });
    }

    // ─── Particles ────────────────────────────────────────────────────────────
    private void SeedParticles()
    {
        _particles.Clear();
        foreach (var z in _gs.Graph.GetAllZones())
            for (int i = 0; i < 8; i++)
                _particles.Add(new Particle(z.Id, z.X, z.Y, _rng));
    }

    // ─── Timers ───────────────────────────────────────────────────────────────
    private void OnDraw(object? s, EventArgs e)
    {
        _globalPulse += 0.08f * (1 + _ms.Intensity);

        // Screen shake decay
        if (_shakeDecay > 0)
        {
            _shakeX = (int)((_rng.NextSingle() * 2 - 1) * _shakeDecay * 5);
            _shakeY = (int)((_rng.NextSingle() * 2 - 1) * _shakeDecay * 5);
            _shakeDecay -= 0.1f;
        }
        else { _shakeX = _shakeY = 0; }

        if (_highlightFade > 0) _highlightFade -= 0.05f;

        // Light sequence cycling
        if (_showLightSeqs && _lightSeqs.Count > 0)
        {
            _lightSeqIdx = (_lightSeqIdx + 1) % _lightSeqs.Count;
            var seq = _lightSeqs[_lightSeqIdx];
            var zones = _gs.Graph.GetAllZones();
            for (int i = 0; i < Math.Min(seq.Length, zones.Count); i++)
                zones[i].LightColor = seq[i];
        }

        // Move particles
        var zoneMap = _gs.Graph.Zones;
        foreach (var p in _particles)
        {
            if (!zoneMap.TryGetValue(p.ZoneId, out var z)) continue;
            p.Update(_ms.Intensity, _rng);

            // Spread: occasionally migrate to a connected zone
            if (_sim.IsRunning && _rng.Next(400) == 0)
            {
                var edges = _gs.Graph.GetEdges(p.ZoneId);
                if (edges.Count > 0)
                {
                    var dest = edges[_rng.Next(edges.Count)];
                    if (zoneMap.TryGetValue(dest.ToId, out var dz))
                    {
                        p.ZoneId = dz.Id;
                        p.HomeX  = dz.X;
                        p.HomeY  = dz.Y;
                    }
                }
            }
        }

        _pbGraph.Invalidate();
        _pbEnergy.Invalidate();
        UpdateInfoPanel();
    }

    private void OnSimTick(object? s, EventArgs e)
    {
        _sim.Tick();

        // Screen shake on peak/drop
        if (_ms.CurrentMood is Mood.Peak or Mood.Drop && _sim.IsRunning)
            _shakeDecay = Math.Max(_shakeDecay, _ms.Intensity * 1.5f);

        _lblMood.Text      = $"Mood: {_ms.CurrentMood}";
        _lblMood.ForeColor = MoodColor(_ms.CurrentMood);
        _lblTrack.Text     = _ms.Current is null ? "Track: —" :
            $"Track: {_ms.Current.Title}  ◆  {_ms.Current.BPM} BPM";
    }

    // ─── Graph paint ─────────────────────────────────────────────────────────
    private void OnGraphPaint(object? s, PaintEventArgs e)
    {
        var g  = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        int ox = _shakeX, oy = _shakeY;

        // ── Background gradient ─────────────────────────────────────────────
        Color bg1 = ThemeHelper.DarkBg;
        Color bg2 = _ms.CurrentMood switch
        {
            Mood.Chill   => Color.FromArgb(10, 20, 45),
            Mood.BuildUp => Color.FromArgb(25, 10, 45),
            Mood.Peak    => Color.FromArgb(40, 5,  20),
            Mood.Drop    => Color.FromArgb(40, 20, 0),
            _            => ThemeHelper.DarkBg
        };
        using var bgBr = new System.Drawing.Drawing2D.LinearGradientBrush(
            _pbGraph.ClientRectangle, bg1, bg2,
            System.Drawing.Drawing2D.LinearGradientMode.ForwardDiagonal);
        g.FillRectangle(bgBr, _pbGraph.ClientRectangle);

        var zones  = _gs.Graph.GetAllZones();
        var allEdges = _gs.Graph.GetAllEdges();

        // ── Edges ──────────────────────────────────────────────────────────
        foreach (var edge in allEdges)
        {
            var from = _gs.Graph.GetZone(edge.FromId);
            var to   = _gs.Graph.GetZone(edge.ToId);
            if (from is null || to is null) continue;

            float alpha = 0.3f + edge.Weight * 0.5f;
            using var pen = new Pen(Color.FromArgb((int)(alpha * 160), ThemeHelper.TextLo), 1.5f)
            {
                DashStyle = System.Drawing.Drawing2D.DashStyle.Dash
            };
            g.DrawLine(pen, from.X + ox, from.Y + oy, to.X + ox, to.Y + oy);

            // Weight label at midpoint
            float mx = (from.X + to.X) / 2 + ox;
            float my = (from.Y + to.Y) / 2 + oy;
            g.DrawString($"{edge.Weight:F1}", new Font("Segoe UI", 7f),
                new SolidBrush(Color.FromArgb(100, ThemeHelper.TextLo)), mx - 8, my - 8);
        }

        // ── Particles ─────────────────────────────────────────────────────
        foreach (var p in _particles)
        {
            var z = _gs.Graph.GetZone(p.ZoneId);
            if (z is null) continue;
            Color pc = Color.FromArgb(180, z.LightColor == Color.DimGray ? Color.White : z.LightColor);
            using var br = new SolidBrush(pc);
            g.FillEllipse(br, p.X + ox - 2, p.Y + oy - 2, 4, 4);
        }

        // ── Zones ─────────────────────────────────────────────────────────
        foreach (var z in zones)
        {
            float cx = z.X + ox;
            float cy = z.Y + oy;
            Color lc = z.LightColor == Color.DimGray ? ThemeHelper.Purple : z.LightColor;
            float pulseR = z.PulseRadius;

            // BFS/DFS highlight
            float hlBFS = _bfsHighlight.Contains(z.Id) ? _highlightFade : 0;
            float hlDFS = _dfsHighlight.Contains(z.Id) ? _highlightFade : 0;

            if (hlBFS > 0)
            {
                using var br = new SolidBrush(Color.FromArgb((int)(hlBFS * 120), ThemeHelper.Cyan));
                g.FillEllipse(br, cx - pulseR * 2, cy - pulseR * 2, pulseR * 4, pulseR * 4);
            }
            if (hlDFS > 0)
            {
                using var br = new SolidBrush(Color.FromArgb((int)(hlDFS * 120), ThemeHelper.Pink));
                g.FillEllipse(br, cx - pulseR * 1.8f, cy - pulseR * 1.8f, pulseR * 3.6f, pulseR * 3.6f);
            }

            // Glow rings
            for (int i = 3; i >= 1; i--)
            {
                float gr = pulseR * (1 + i * 0.5f);
                int   ga = (int)(40f * _ms.Intensity / i);
                using var gb = new SolidBrush(Color.FromArgb(ga, lc));
                g.FillEllipse(gb, cx - gr, cy - gr, gr * 2, gr * 2);
            }

            // Zone body
            float density = z.CrowdDensity;
            Color bodyColor = density > 0.8f
                ? ThemeHelper.LerpColor(lc, Color.OrangeRed, 0.5f)
                : lc;

            using var bodyBr = new SolidBrush(Color.FromArgb(220, bodyColor));
            g.FillEllipse(bodyBr, cx - pulseR, cy - pulseR, pulseR * 2, pulseR * 2);

            // Strobe flash
            bool strobe = _sim.Lights.Any(l => l.ZoneId == z.Id && l.Strobe);
            if (strobe && _rng.Next(3) == 0)
            {
                using var sb = new SolidBrush(Color.FromArgb(100, Color.White));
                g.FillEllipse(sb, cx - pulseR, cy - pulseR, pulseR * 2, pulseR * 2);
            }

            // Border
            using var borderPen = new Pen(Color.FromArgb(200, Color.White), 1.5f);
            g.DrawEllipse(borderPen, cx - pulseR, cy - pulseR, pulseR * 2, pulseR * 2);

            // Labels
            using var nameFont = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            using var statFont = new Font("Segoe UI", 7f);
            var nameSize = g.MeasureString(z.Name, nameFont);
            g.DrawString(z.Name, nameFont, Brushes.White, cx - nameSize.Width / 2, cy - nameSize.Height / 2 - 4);

            string stat = $"{z.CurrentCrowd}/{z.Capacity}  E:{z.Energy:F0}";
            var statSize = g.MeasureString(stat, statFont);
            g.DrawString(stat, statFont, new SolidBrush(ThemeHelper.TextLo), cx - statSize.Width / 2, cy + pulseR + 2);
        }

        // ── Overlay: BFS order ─────────────────────────────────────────────
        if (_bfsHighlight.Count > 0 && _highlightFade > 0)
        {
            string txt = "BFS: " + string.Join("→", _bfsHighlight.Select(id => _gs.Graph.GetZone(id)?.Name?.Split(' ')[0] ?? "?"));
            g.DrawString(txt, new Font("Consolas", 8f, FontStyle.Bold),
                new SolidBrush(Color.FromArgb((int)(_highlightFade * 220), ThemeHelper.Cyan)), 8, 8);
        }
        if (_dfsHighlight.Count > 0 && _highlightFade > 0)
        {
            string txt = "DFS: " + string.Join("→", _dfsHighlight.Select(id => _gs.Graph.GetZone(id)?.Name?.Split(' ')[0] ?? "?"));
            g.DrawString(txt, new Font("Consolas", 8f, FontStyle.Bold),
                new SolidBrush(Color.FromArgb((int)(_highlightFade * 220), ThemeHelper.Pink)), 8, 22);
        }
    }

    // ─── Energy bar paint ─────────────────────────────────────────────────────
    private void OnEnergyPaint(object? s, PaintEventArgs e)
    {
        var g  = e.Graphics;
        var pb = (PictureBox)s!;
        int w  = pb.Width, h = pb.Height;
        float energy = _sim.GlobalEnergy;
        int fw = (int)(w * energy / 100f);

        g.FillRectangle(new SolidBrush(ThemeHelper.CardBg), 0, 0, w, h);
        if (fw > 0)
        {
            Color c1 = ThemeHelper.EnergyLow;
            Color c2 = ThemeHelper.EnergyColor(energy);
            using var br = new System.Drawing.Drawing2D.LinearGradientBrush(
                new Rectangle(0, 0, Math.Max(fw, 1), h), c1, c2,
                System.Drawing.Drawing2D.LinearGradientMode.Horizontal);
            g.FillRectangle(br, 0, 0, fw, h);
        }
        g.DrawRectangle(new Pen(ThemeHelper.Purple, 1f), 0, 0, w - 1, h - 1);
    }

    // ─── Button handlers ──────────────────────────────────────────────────────
    private void OnBFS(object? s, EventArgs e)
    {
        var zones = _gs.Graph.GetAllZones();
        if (zones.Count == 0) return;
        _bfsHighlight = _gs.RunBFS(zones[0].Id);
        _highlightFade = 1.0f;
        AddLog(_gs.BFSDescription(zones[0].Id));
        AddLog($"   BFS Queue used internally. Visited: {_bfsHighlight.Count} zones.");
    }

    private void OnDFS(object? s, EventArgs e)
    {
        var zones = _gs.Graph.GetAllZones();
        if (zones.Count == 0) return;
        _dfsHighlight = _gs.RunDFS(zones[0].Id);
        _highlightFade = 1.0f;
        AddLog(_gs.DFSDescription(zones[0].Id));
        AddLog($"   DFS recursion depth traversal. Visited: {_dfsHighlight.Count} zones.");
    }

    private void OnLightSeqs(object? s, EventArgs e)
    {
        Color[] palette = { Color.Red, Color.Blue, Color.Lime, Color.Magenta, Color.Cyan };
        _lightSeqs    = AlgorithmService.GenerateLightingSequences(palette, 3, 64);
        _showLightSeqs = !_showLightSeqs;
        AddLog(_showLightSeqs
            ? $"▶ Lighting sequences ACTIVE — {_lightSeqs.Count} combinations (recursive backtracking, palette={palette.Length}, len=3)"
            : "■ Lighting sequences OFF");
    }

    private void OnCombos(object? s, EventArgs e)
    {
        var zones  = _gs.Graph.GetAllZones().Take(4).ToList();
        var combos = AlgorithmService.Combinations(zones, 2);
        AddLog($"── Zone Combinations C({zones.Count},2) = {combos.Count} ─────────────────");
        foreach (var c in combos)
            AddLog("   ♦ " + string.Join(" + ", c.Select(z => z.Name)));

        var perms = AlgorithmService.Permutations(zones.Take(3).ToList());
        AddLog($"── Zone Permutations P(3,3) = {perms.Count} ─────────────────");
        AddLog("   First: " + string.Join("→", perms[0].Select(z => z.Name)));
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────
    private void UpdateStatus()
    {
        _lblStatus.Text      = _sim.IsRunning ? "● RUNNING" : "● STOPPED";
        _lblStatus.ForeColor = _sim.IsRunning ? ThemeHelper.Green : Color.OrangeRed;
        SeedParticles();
    }

    private void OnEnergyUpdated(float e)
    {
        if (InvokeRequired) { Invoke(() => OnEnergyUpdated(e)); return; }
        _lblEnergy.Text      = $"{(int)e}%";
        _lblEnergy.ForeColor = ThemeHelper.EnergyColor(e);
    }

    private void UpdateInfoPanel()
    {
        var info = Controls.Find("lbInfo", true).OfType<ListBox>().FirstOrDefault();
        if (info is null) return;
        info.Items.Clear();
        info.Items.Add($"ArrayList   : {AlgorithmService.ZoneArrayList.Count} zones");
        info.Items.Add($"SortedList  : {AlgorithmService.ZoneSortedList.Count} entries");
        info.Items.Add($"Hashtable   : {AlgorithmService.CrowdHashtable.Count} crowds");
        info.Items.Add($"Dictionary  : {AlgorithmService.ZoneDict.Count} zones");
        info.Items.Add($"Stack (hist): {AlgorithmService.RecentlyPlayed.Count} tracks");
        info.Items.Add($"Queue (play): {AlgorithmService.PlayQueue.Count} tracks");
        info.Items.Add($"Graph edges : {_gs.Graph.GetAllEdges().Count}");
        info.Items.Add($"Particles   : {_particles.Count}");
    }

    private void AddLog(string msg)
    {
        if (InvokeRequired) { Invoke(() => AddLog(msg)); return; }
        _lbLog.Items.Insert(0, msg);
        if (_lbLog.Items.Count > 300) _lbLog.Items.RemoveAt(_lbLog.Items.Count - 1);
    }

    private static Color MoodColor(Mood m) => m switch
    {
        Mood.Chill   => ThemeHelper.Cyan,
        Mood.BuildUp => ThemeHelper.Purple,
        Mood.Peak    => ThemeHelper.Pink,
        Mood.Drop    => ThemeHelper.Gold,
        _            => ThemeHelper.TextHi
    };

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _drawTimer.Stop();
        _simTimer.Stop();
        _sim.Log           -= AddLog;
        _sim.EnergyUpdated -= OnEnergyUpdated;
        base.OnFormClosing(e);
    }
}

// ─── Particle helper class ────────────────────────────────────────────────────
internal class Particle
{
    public int   ZoneId { get; set; }
    public float HomeX  { get; set; }
    public float HomeY  { get; set; }
    public float X      { get; private set; }
    public float Y      { get; private set; }
    private float _vx, _vy;

    public Particle(int zoneId, float homeX, float homeY, Random rng)
    {
        ZoneId = zoneId; HomeX = homeX; HomeY = homeY;
        float angle = rng.NextSingle() * MathF.PI * 2;
        float r     = rng.NextSingle() * 30f;
        X = homeX + MathF.Cos(angle) * r;
        Y = homeY + MathF.Sin(angle) * r;
        _vx = (rng.NextSingle() - 0.5f) * 2f;
        _vy = (rng.NextSingle() - 0.5f) * 2f;
    }

    public void Update(float intensity, Random rng)
    {
        float speed = 0.5f + intensity * 2.5f;
        // Spring toward home with jitter
        float dx = HomeX - X;
        float dy = HomeY - Y;
        _vx += dx * 0.01f + (rng.NextSingle() - 0.5f) * speed;
        _vy += dy * 0.01f + (rng.NextSingle() - 0.5f) * speed;
        _vx *= 0.85f;
        _vy *= 0.85f;
        X   += _vx;
        Y   += _vy;

        // Clamp to max orbit
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        if (dist > 55f)
        {
            X = HomeX + (X - HomeX) * 55f / dist;
            Y = HomeY + (Y - HomeY) * 55f / dist;
        }
    }
}
