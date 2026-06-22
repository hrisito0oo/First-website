namespace DiscoControlCentre.Models;

public class LightState
{
    public int    ZoneId    { get; set; }
    public Color  Color     { get; set; }
    public float  Intensity { get; set; }
    public bool   Strobe    { get; set; }
    public long   Timestamp { get; set; }

    public LightState(int zoneId, Color color, float intensity, bool strobe = false)
    {
        ZoneId    = zoneId;
        Color     = color;
        Intensity = intensity;
        Strobe    = strobe;
        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    public override string ToString() =>
        $"Zone {ZoneId}: {Color.Name} @ {Intensity:P0}{(Strobe ? " [STROBE]" : "")}";
}
