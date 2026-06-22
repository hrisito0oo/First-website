namespace DiscoControlCentre.Models;

public class Edge
{
    public int   FromId { get; set; }
    public int   ToId   { get; set; }
    public float Weight { get; set; }

    public Edge(int fromId, int toId, float weight = 1f)
    {
        FromId = fromId;
        ToId   = toId;
        Weight = weight;
    }

    public override string ToString() => $"Zone {FromId} ──({Weight:F1})──► Zone {ToId}";
}
