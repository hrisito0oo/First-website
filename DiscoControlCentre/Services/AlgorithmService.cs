using System.Collections;
using System.Text.RegularExpressions;
using DiscoControlCentre.Models;

namespace DiscoControlCentre.Services;

public static class AlgorithmService
{
    // ═══════════════════════════════════════════════════════════════════════════
    // ALL REQUIRED COLLECTIONS
    // ═══════════════════════════════════════════════════════════════════════════
    public static readonly ArrayList   ZoneArrayList   = new();
    public static readonly SortedList  ZoneSortedList  = new();      // name → Zone
    public static readonly Hashtable   CrowdHashtable  = new();      // zoneId → crowd
    public static readonly Dictionary<int, Zone> ZoneDict = new();
    public static readonly Stack<DJTrack>  RecentlyPlayed = new();
    public static readonly Queue<DJTrack>  PlayQueue      = new();

    // ═══════════════════════════════════════════════════════════════════════════
    // REGEX VALIDATION
    // ═══════════════════════════════════════════════════════════════════════════
    private static readonly Regex RxZoneName = new(@"^[A-Za-z\s]{2,30}$",      RegexOptions.Compiled);
    private static readonly Regex RxDJName   = new(@"^DJ\s[A-Za-z0-9\s]{1,24}$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex RxNumeric  = new(@"^\d{1,6}$",               RegexOptions.Compiled);

    public static (bool ok, string err) ValidateZoneName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))    return (false, "Name is required.");
        if (!RxZoneName.IsMatch(name.Trim()))   return (false, "Zone name: 2-30 letters & spaces only.");
        return (true, "");
    }

    public static (bool ok, string err) ValidateDJName(string name)
    {
        if (!RxDJName.IsMatch(name?.Trim() ?? ""))
            return (false, "DJ name must start with 'DJ ' followed by letters/numbers (e.g. DJ Apex).");
        return (true, "");
    }

    public static (bool ok, string err) ValidateNumeric(string value, int min = 1, int max = 9999)
    {
        if (!RxNumeric.IsMatch(value?.Trim() ?? ""))
            return (false, "Must be a positive integer.");
        int v = int.Parse(value.Trim());
        if (v < min || v > max) return (false, $"Must be between {min} and {max}.");
        return (true, "");
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // BUBBLE SORT – zones by crowd density (ascending)
    // ═══════════════════════════════════════════════════════════════════════════
    public static List<Zone> BubbleSortByDensity(List<Zone> zones)
    {
        var list = zones.ToList();
        for (int i = 0; i < list.Count - 1; i++)
            for (int j = 0; j < list.Count - i - 1; j++)
                if (list[j].CrowdDensity > list[j + 1].CrowdDensity)
                    (list[j], list[j + 1]) = (list[j + 1], list[j]);
        return list;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // BINARY SEARCH – find zone index by energy in a sorted list
    // ═══════════════════════════════════════════════════════════════════════════
    public static int BinarySearchByEnergy(List<Zone> sorted, float target)
    {
        int lo = 0, hi = sorted.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            float diff = sorted[mid].Energy - target;
            if (MathF.Abs(diff) < 1f) return mid;
            if (diff < 0) lo = mid + 1; else hi = mid - 1;
        }
        return -1;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // MERGE SORTED PLAYLISTS (merge-sort merge step)
    // ═══════════════════════════════════════════════════════════════════════════
    public static List<DJTrack> MergePlaylists(List<DJTrack> a, List<DJTrack> b)
    {
        var merged = new List<DJTrack>(a.Count + b.Count);
        int i = 0, j = 0;
        while (i < a.Count && j < b.Count)
            merged.Add(a[i].BPM <= b[j].BPM ? a[i++] : b[j++]);
        while (i < a.Count) merged.Add(a[i++]);
        while (j < b.Count) merged.Add(b[j++]);
        return merged;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // PERMUTATIONS (backtracking recursion)
    // ═══════════════════════════════════════════════════════════════════════════
    public static List<List<T>> Permutations<T>(List<T> items)
    {
        var result = new List<List<T>>();
        Permute(items.ToList(), 0, result);
        return result;
    }

    private static void Permute<T>(List<T> items, int start, List<List<T>> result)
    {
        if (start == items.Count) { result.Add(new List<T>(items)); return; }
        for (int i = start; i < items.Count; i++)
        {
            (items[start], items[i]) = (items[i], items[start]);
            Permute(items, start + 1, result);
            (items[start], items[i]) = (items[i], items[start]);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // COMBINATIONS (backtracking recursion)
    // ═══════════════════════════════════════════════════════════════════════════
    public static List<List<T>> Combinations<T>(List<T> items, int k)
    {
        var result = new List<List<T>>();
        Combine(items, k, 0, new List<T>(), result);
        return result;
    }

    private static void Combine<T>(List<T> items, int k, int start, List<T> cur, List<List<T>> result)
    {
        if (cur.Count == k) { result.Add(new List<T>(cur)); return; }
        for (int i = start; i < items.Count; i++)
        {
            cur.Add(items[i]);
            Combine(items, k, i + 1, cur, result);
            cur.RemoveAt(cur.Count - 1);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // RECURSIVE LIGHTING SEQUENCE GENERATOR
    // ═══════════════════════════════════════════════════════════════════════════
    public static List<Color[]> GenerateLightingSequences(Color[] palette, int length, int maxResults = 64)
    {
        var result = new List<Color[]>();
        GenLight(palette, length, new Color[length], 0, result, maxResults);
        return result;
    }

    private static void GenLight(Color[] pal, int len, Color[] cur, int pos,
                                  List<Color[]> result, int maxResults)
    {
        if (result.Count >= maxResults) return;
        if (pos == len) { result.Add((Color[])cur.Clone()); return; }
        foreach (var c in pal)
        {
            cur[pos] = c;
            GenLight(pal, len, cur, pos + 1, result, maxResults);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // SYNC COLLECTIONS with current zone list
    // ═══════════════════════════════════════════════════════════════════════════
    public static void SyncCollections(List<Zone> zones)
    {
        ZoneArrayList.Clear();
        ZoneSortedList.Clear();
        CrowdHashtable.Clear();
        ZoneDict.Clear();

        foreach (var z in zones)
        {
            ZoneArrayList.Add(z);
            string key = z.Name;
            int suffix = 0;
            while (ZoneSortedList.ContainsKey(key)) key = $"{z.Name}_{++suffix}";
            ZoneSortedList.Add(key, z);
            CrowdHashtable[z.Id] = z.CurrentCrowd;
            ZoneDict[z.Id] = z;
        }
    }
}
