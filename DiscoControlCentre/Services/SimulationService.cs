using DiscoControlCentre.Models;

namespace DiscoControlCentre.Services;

public class SimulationService
{
    private readonly GraphService      _graph;
    private readonly MusicMixerService _music;
    private readonly Random            _rng = new();

    public bool   IsRunning    { get; private set; }
    public float  GlobalEnergy { get; private set; } = 30f;
    public List<LightState> Lights { get; } = new();

    public event Action<string>? Log;
    public event Action<float>?  EnergyUpdated;

    public SimulationService(GraphService graph, MusicMixerService music)
    {
        _graph = graph;
        _music = music;
    }

    public void Start()
    {
        IsRunning = true;
        _music.Play();
        Emit("▶  Simulation STARTED – music playing");
    }

    public void Stop()
    {
        IsRunning = false;
        _music.Pause();
        Emit("■  Simulation STOPPED");
    }

    // Called by UI timer (every second)
    public void Tick()
    {
        if (!IsRunning) return;

        _music.Tick();
        TickCrowd();
        TickLights();
        TickEnergy();

        string mood    = _music.CurrentMood.ToString();
        string track   = _music.Current?.Title ?? "—";
        string bpm     = _music.Current?.BPM.ToString() ?? "—";
        Emit($"[{DateTime.Now:HH:mm:ss}] Energy {GlobalEnergy:F0}%  |  {track}  |  {mood}  |  {bpm} BPM");
    }

    // ─── Crowd ────────────────────────────────────────────────────────────────
    private void TickCrowd()
    {
        var zones = _graph.Graph.GetAllZones();
        foreach (var z in zones)
        {
            int delta = (int)(_rng.NextSingle() * 12 - 6 + z.Energy * _music.Intensity * 0.05f);
            z.CurrentCrowd = Math.Clamp(z.CurrentCrowd + delta, 0, z.Capacity);
        }

        // Periodic BFS crowd spread
        if (_rng.Next(8) == 0 && zones.Count > 0)
        {
            var start = zones[_rng.Next(zones.Count)];
            _graph.SpreadCrowd(start.Id, 0.04f);
        }

        AlgorithmService.SyncCollections(zones);
    }

    // ─── Lights ───────────────────────────────────────────────────────────────
    private void TickLights()
    {
        Lights.Clear();
        float intensity = _music.Intensity;
        var mood = _music.CurrentMood;

        Color moodColor = mood switch
        {
            Mood.Chill   => Color.FromArgb(30, 120, 255),
            Mood.BuildUp => Color.FromArgb(160, 40, 255),
            Mood.Peak    => Color.FromArgb(255, 40, 80),
            Mood.Drop    => Color.FromArgb(255, 160, 0),
            _            => Color.White
        };

        foreach (var z in _graph.Graph.GetAllZones())
        {
            bool strobe = mood == Mood.Drop && _rng.Next(3) == 0;

            // Vary color per zone slightly
            var c = Color.FromArgb(
                Math.Clamp(moodColor.R + _rng.Next(-20, 20), 0, 255),
                Math.Clamp(moodColor.G + _rng.Next(-20, 20), 0, 255),
                Math.Clamp(moodColor.B + _rng.Next(-20, 20), 0, 255));

            Lights.Add(new LightState(z.Id, c, intensity, strobe));
            z.LightColor = c;

            // Pulse radius animation
            z.PulsePhase += intensity * 0.4f;
            z.PulseRadius = 40f + MathF.Sin(z.PulsePhase) * 12f * intensity;

            // Energy update
            float crowdFactor = z.CrowdDensity;
            z.Energy = Math.Clamp(z.Energy + (intensity - 0.5f) * crowdFactor * 3f, 0, 100);
        }
    }

    // ─── Global energy ────────────────────────────────────────────────────────
    private void TickEnergy()
    {
        var zones = _graph.Graph.GetAllZones();
        if (zones.Count == 0) return;

        float crowd = zones.Average(z => z.CrowdDensity);
        float music = _music.Intensity;
        float light = Lights.Count > 0 ? Lights.Average(l => l.Intensity) : 0f;

        GlobalEnergy = Math.Clamp(crowd * 40f + music * 40f + light * 20f, 0f, 100f);
        EnergyUpdated?.Invoke(GlobalEnergy);
    }

    private void Emit(string msg) => Log?.Invoke(msg);
}
