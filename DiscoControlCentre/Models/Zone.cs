namespace DiscoControlCentre.Models;

public class Zone
{
    public int    Id           { get; set; }
    public string Name         { get; set; } = "";
    public int    Capacity     { get; set; }
    public int    CurrentCrowd { get; set; }
    public float  Energy       { get; set; }
    public Color  LightColor   { get; set; } = Color.DimGray;
    public bool   IsActive     { get; set; } = true;
    public float  X            { get; set; }
    public float  Y            { get; set; }
    public float  PulseRadius  { get; set; } = 40f;
    public float  PulsePhase   { get; set; }

    public Zone() { }

    public Zone(int id, string name, int capacity, float x, float y)
    {
        Id = id; Name = name; Capacity = capacity; X = x; Y = y;
    }

    public float CrowdDensity => Capacity > 0 ? (float)CurrentCrowd / Capacity : 0f;

    public override string ToString() => $"{Name} ({CurrentCrowd}/{Capacity})";
}
