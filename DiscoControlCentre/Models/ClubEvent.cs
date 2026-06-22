namespace DiscoControlCentre.Models;

public class ClubEvent
{
    public int            Id          { get; set; }
    public string         Name        { get; set; } = "";
    public DateTime       ScheduledAt { get; set; }
    public int            ZoneId      { get; set; }
    public string         DJName      { get; set; } = "";
    public List<ClubEvent> Children   { get; set; } = new();

    public ClubEvent() { }

    public ClubEvent(int id, string name, DateTime scheduledAt, int zoneId, string djName)
    {
        Id = id; Name = name; ScheduledAt = scheduledAt;
        ZoneId = zoneId; DJName = djName;
    }

    public override string ToString() => $"[{ScheduledAt:HH:mm}] {Name} – DJ: {DJName}";
}
