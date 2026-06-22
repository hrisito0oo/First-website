namespace DiscoControlCentre.Models;

public enum Mood { Chill, BuildUp, Peak, Drop }

public class DJTrack
{
    public int    Id          { get; set; }
    public string Title       { get; set; } = "";
    public string Artist      { get; set; } = "";
    public int    Duration    { get; set; }
    public Mood   Mood        { get; set; }
    public int    BPM         { get; set; }
    public float  EnergyBoost { get; set; }

    public DJTrack() { }

    public DJTrack(int id, string title, string artist, int duration, Mood mood, int bpm, float energyBoost)
    {
        Id = id; Title = title; Artist = artist; Duration = duration;
        Mood = mood; BPM = bpm; EnergyBoost = energyBoost;
    }

    public override string ToString() => $"{Artist} – {Title} [{Mood}] {BPM} BPM";
}
