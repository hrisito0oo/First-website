using DiscoControlCentre.Models;

namespace DiscoControlCentre.DataStructures;

public class Graph
{
    private readonly Dictionary<int, List<Edge>> _adj  = new();
    private readonly Dictionary<int, Zone>       _zones = new();

    public IReadOnlyDictionary<int, Zone>       Zones         => _zones;
    public IReadOnlyDictionary<int, List<Edge>> AdjacencyList => _adj;

    // ─── Mutators ────────────────────────────────────────────────────────────
    public void AddZone(Zone zone)
    {
        _zones[zone.Id] = zone;
        _adj.TryAdd(zone.Id, new List<Edge>());
    }

    public void RemoveZone(int id)
    {
        _zones.Remove(id);
        _adj.Remove(id);
        foreach (var edges in _adj.Values)
            edges.RemoveAll(e => e.ToId == id);
    }

    public void AddEdge(int from, int to, float weight = 1f)
    {
        _adj.TryAdd(from, new List<Edge>());
        _adj.TryAdd(to,   new List<Edge>());
        if (!_adj[from].Any(e => e.ToId == to)) _adj[from].Add(new Edge(from, to, weight));
        if (!_adj[to].Any(e => e.ToId == from)) _adj[to].Add(new Edge(to, from, weight));
    }

    public void RemoveEdge(int from, int to)
    {
        if (_adj.ContainsKey(from)) _adj[from].RemoveAll(e => e.ToId == to);
        if (_adj.ContainsKey(to))   _adj[to].RemoveAll(e => e.ToId == from);
    }

    // ─── BFS ─────────────────────────────────────────────────────────────────
    public List<int> BFS(int startId)
    {
        var visited = new HashSet<int>();
        var queue   = new Queue<int>();
        var result  = new List<int>();

        if (!_zones.ContainsKey(startId)) return result;

        queue.Enqueue(startId);
        visited.Add(startId);

        while (queue.Count > 0)
        {
            int cur = queue.Dequeue();
            result.Add(cur);
            if (!_adj.ContainsKey(cur)) continue;
            foreach (var e in _adj[cur].OrderBy(x => x.ToId))
            {
                if (visited.Add(e.ToId))
                    queue.Enqueue(e.ToId);
            }
        }
        return result;
    }

    // ─── DFS ─────────────────────────────────────────────────────────────────
    public List<int> DFS(int startId)
    {
        var visited = new HashSet<int>();
        var result  = new List<int>();
        if (_zones.ContainsKey(startId))
            DfsRecurse(startId, visited, result);
        return result;
    }

    private void DfsRecurse(int id, HashSet<int> visited, List<int> result)
    {
        visited.Add(id);
        result.Add(id);
        if (!_adj.ContainsKey(id)) return;
        foreach (var e in _adj[id].OrderBy(x => x.ToId))
            if (visited.Add(e.ToId))
                DfsRecurse(e.ToId, visited, result);
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────
    public List<Zone>  GetAllZones()       => _zones.Values.ToList();
    public Zone?       GetZone(int id)     => _zones.GetValueOrDefault(id);
    public List<Edge>  GetEdges(int zoneId) =>
        _adj.TryGetValue(zoneId, out var list) ? list : new List<Edge>();

    public List<Edge> GetAllEdges()
    {
        var seen   = new HashSet<(int, int)>();
        var result = new List<Edge>();
        foreach (var edges in _adj.Values)
        foreach (var e in edges)
        {
            var key = e.FromId < e.ToId ? (e.FromId, e.ToId) : (e.ToId, e.FromId);
            if (seen.Add(key)) result.Add(e);
        }
        return result;
    }
}
