using DiscoControlCentre.Services;

namespace DiscoControlCentre;

public static class ServiceLocator
{
    public static readonly GraphService Graph;
    public static readonly MusicMixerService Music;
    public static readonly SimulationService Simulation;

    static ServiceLocator()
    {
        Graph = new GraphService();
        Music = new MusicMixerService();
        Simulation = new SimulationService(Graph, Music);
    }
}
