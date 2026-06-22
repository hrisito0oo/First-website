using DiscoControlCentre.DataStructures;
using DiscoControlCentre.Models;

namespace DiscoControlCentre.Services;

public class MusicMixerService
{
    // ─── Internal state ───────────────────────────────────────────────────────
    private readonly Stack<DJTrack>    _history   = new();
    private readonly Queue<DJTrack>    _queue     = new();
    private readonly List<DJTrack>     _library   = new();
    private readonly PlaylistTree      _tree      = new();
    private int                        _elapsed;      // seconds into current track

    // ─── Public state ─────────────────────────────────────────────────────────
    public DJTrack?  Current      { get; private set; }
    public bool      IsPlaying    { get; private set; }
    public Mood      CurrentMood  { get; private set; } = Mood.Chill;
    public float     Intensity    { get; private set; } = 0.2f;
    public int       Elapsed      => _elapsed;
    public int       Duration     => Current?.Duration ?? 1;
    public float     Progress     => Current is null ? 0 : (float)_elapsed / Current.Duration;

    public IReadOnlyList<DJTrack>  Library => _library;
    public Stack<DJTrack>          History => _history;
    public Queue<DJTrack>          Queue   => _queue;
    public PlaylistTree            Tree    => _tree;

    // ─── Events ───────────────────────────────────────────────────────────────
    public event Action<DJTrack>? TrackChanged;
    public event Action<Mood>?    MoodChanged;

    // ─── Constructor ──────────────────────────────────────────────────────────
    public MusicMixerService()
    {
        Seed();
        _tree.Build(_library);
    }

    private void Seed()
    {
        var tracks = new DJTrack[]
        {
            new(1, "Midnight Chill",   "DJ Serenity",  240, Mood.Chill,   90,  0.20f),
            new(2, "Ocean Breeze",     "DJ Serenity",  210, Mood.Chill,   95,  0.18f),
            new(3, "Rising Tide",      "DJ Phoenix",   185, Mood.BuildUp, 120, 0.42f),
            new(4, "Electric Storm",   "DJ Phoenix",   200, Mood.BuildUp, 128, 0.55f),
            new(5, "Apex Burst",       "DJ Apex",      155, Mood.Peak,    140, 0.82f),
            new(6, "Neon Rush",        "DJ Apex",      162, Mood.Peak,    145, 0.90f),
            new(7, "Bass Drop X",      "DJ Dominator", 175, Mood.Drop,    150, 1.00f),
            new(8, "Tunnel Vision",    "DJ Dominator", 190, Mood.Drop,    148, 0.95f),
        };

        _library.AddRange(tracks);

        // Seed the static AlgorithmService queue/stack as well
        foreach (var t in tracks)
            AlgorithmService.PlayQueue.Enqueue(t);

        // Prime the play queue
        _queue.Enqueue(tracks[0]);
        _queue.Enqueue(tracks[2]);
        _queue.Enqueue(tracks[4]);
        _queue.Enqueue(tracks[6]);
    }

    // ─── Transport ────────────────────────────────────────────────────────────
    public void Play()
    {
        if (Current is null && _queue.Count > 0) Advance();
        IsPlaying = true;
    }

    public void Pause() => IsPlaying = false;

    public void Stop()
    {
        IsPlaying = false;
        Current   = null;
        _elapsed  = 0;
        Intensity = 0f;
    }

    public void Next()
    {
        if (Current is not null)
        {
            _history.Push(Current);
            AlgorithmService.RecentlyPlayed.Push(Current);
        }
        Advance();
    }

    private void Advance()
    {
        if (_queue.Count == 0)
        {
            // Wrap around – re-queue the library in current mood order
            foreach (var t in _library.Where(t => t.Mood == CurrentMood))
                _queue.Enqueue(t);
            if (_queue.Count == 0) foreach (var t in _library) _queue.Enqueue(t);
        }
        Current  = _queue.Dequeue();
        _elapsed = 0;
        UpdateMood(Current.Mood);
        TrackChanged?.Invoke(Current);
    }

    // ─── Mood control ─────────────────────────────────────────────────────────
    public void SetMood(Mood mood)
    {
        foreach (var t in _library.Where(t => t.Mood == mood))
            _queue.Enqueue(t);
        UpdateMood(mood);
        MoodChanged?.Invoke(mood);
    }

    private void UpdateMood(Mood mood)
    {
        CurrentMood = mood;
        Intensity = mood switch
        {
            Mood.Chill   => 0.2f,
            Mood.BuildUp => 0.5f,
            Mood.Peak    => 0.85f,
            Mood.Drop    => 1.0f,
            _            => 0.5f
        };
    }

    // ─── Simulation tick (called every second) ────────────────────────────────
    public void Tick()
    {
        if (!IsPlaying || Current is null) return;
        _elapsed++;

        // Smooth intensity ramp
        float progress = Progress;
        float base_    = Current.EnergyBoost;
        Intensity = Math.Clamp(base_ * (0.5f + progress * 0.5f), 0f, 1f);

        if (_elapsed >= Current.Duration) Next();
    }

    // ─── Queue helpers ────────────────────────────────────────────────────────
    public void Enqueue(DJTrack track)  => _queue.Enqueue(track);

    public List<DJTrack> SortedByBPM()
        => _library.OrderBy(t => t.BPM).ToList();

    public List<DJTrack> MergeWith(List<DJTrack> other)
    {
        var a = _library.OrderBy(t => t.BPM).ToList();
        var b = other.OrderBy(t => t.BPM).ToList();
        return AlgorithmService.MergePlaylists(a, b);
    }

    public List<List<DJTrack>> TrackPermutations(int n)
        => AlgorithmService.Permutations(_library.Take(n).ToList());

    public List<List<DJTrack>> TrackCombinations(int n, int k)
        => AlgorithmService.Combinations(_library.Take(n).ToList(), k);
}
