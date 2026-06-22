using DiscoControlCentre.DataStructures;
using DiscoControlCentre.Models;

namespace DiscoControlCentre.Services;

public class GraphService
{
    public Graph Graph { get; } = new();
    private int _nextId = 1;

    public event Action? ZonesChanged;

    public GraphService() => SeedData();

    // ─── Seed ────────────────────────────────────────────────────────────────
    private void SeedData()
    {
        var zones = new[]
        {
            new Zone(_nextId++, "Dance Floor",  200, 310, 260),
            new Zone(_nextId++, "VIP Lounge",    50, 140, 155),
            new Zone(_nextId++, "Bar",            80, 470, 155),
            new Zone(_nextId++, "Entrance",      100, 310, 405),
            new Zone(_nextId++, "Stage",          30, 310, 105),
        };

        int[] crowds  = { 130, 35, 55, 45, 20 };
        float[] nrg   = { 72, 38, 48, 28, 85 };
        Color[] colors = { Color.MediumPurple, Color.Gold, Color.Cyan, Color.LimeGreen, Color.OrangeRed };

        for (int i = 0; i < zones.Length; i++)
        {
            zones[i].CurrentCrowd = crowds[i];
            zones[i].Energy       = nrg[i];
            zones[i].LightColor   = colors[i];
            Graph.AddZone(zones[i]);
        }

        Graph.AddEdge(1, 2, 0.5f);
        Graph.AddEdge(1, 3, 0.7f);
        Graph.AddEdge(1, 4, 0.9f);
        Graph.AddEdge(1, 5, 0.8f);
        Graph.AddEdge(2, 3, 0.3f);
        Graph.AddEdge(3, 4, 0.6f);
        Graph.AddEdge(4, 5, 0.4f);

        AlgorithmService.SyncCollections(Graph.GetAllZones());
    }

    // ─── Zone CRUD ────────────────────────────────────────────────────────────
    public Zone AddZone(string name, int capacity)
    {
        float angle = Random.Shared.NextSingle() * MathF.PI * 2;
        float r     = 130f + Random.Shared.NextSingle() * 100f;
        var zone    = new Zone(_nextId++, name, capacity, 310 + r * MathF.Cos(angle), 260 + r * MathF.Sin(angle));
        zone.LightColor = Color.DimGray;
        Graph.AddZone(zone);
        AlgorithmService.SyncCollections(Graph.GetAllZones());
        ZonesChanged?.Invoke();
        return zone;
    }

    public void UpdateZone(Zone zone)
    {
        AlgorithmService.SyncCollections(Graph.GetAllZones());
        ZonesChanged?.Invoke();
    }

    public void RemoveZone(int id)
    {
        Graph.RemoveZone(id);
        AlgorithmService.SyncCollections(Graph.GetAllZones());
        ZonesChanged?.Invoke();
    }

    // ─── Edge management ──────────────────────────────────────────────────────
    public void AddEdge(int from, int to, float weight = 1f)
    {
        Graph.AddEdge(from, to, weight);
        ZonesChanged?.Invoke();
    }

    public void RemoveEdge(int from, int to)
    {
        Graph.RemoveEdge(from, to);
        ZonesChanged?.Invoke();
    }

    // ─── Algorithms ───────────────────────────────────────────────────────────
    public List<int> RunBFS(int startId) => Graph.BFS(startId);
    public List<int> RunDFS(int startId) => Graph.DFS(startId);

    public string BFSDescription(int startId)
    {
        var ids = RunBFS(startId);
        var names = ids.Select(id => Graph.GetZone(id)?.Name ?? $"#{id}");
        return "BFS: " + string.Join(" → ", names);
    }

    public string DFSDescription(int startId)
    {
        var ids = RunDFS(startId);
        var names = ids.Select(id => Graph.GetZone(id)?.Name ?? $"#{id}");
        return "DFS: " + string.Join(" → ", names);
    }

    // ─── Crowd Spreading via BFS ──────────────────────────────────────────────
    public void SpreadCrowd(int startId, float factor)
    {
        var order = Graph.BFS(startId);
        var zones = Graph.Zones;
        for (int i = 1; i < order.Count; i++)
        {
            if (!zones.TryGetValue(order[i], out var z)) continue;
            int add = (int)(zones[order[0]].CurrentCrowd * factor / i);
            z.CurrentCrowd = Math.Min(z.Capacity, z.CurrentCrowd + add);
        }
        AlgorithmService.SyncCollections(Graph.GetAllZones());
    }
}
