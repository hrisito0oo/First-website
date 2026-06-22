namespace DiscoControlCentre.Services;

public static class SoundService
{
    // All Console.Beep calls run on background threads so UI never blocks.

    public static void PlayChillTone()    => Task.Run(Chill);
    public static void PlayBuildUpTone()  => Task.Run(BuildUp);
    public static void PlayPeakTone()     => Task.Run(Peak);
    public static void PlayDropTone()     => Task.Run(Drop);
    public static void PlayCashSound()    => Task.Run(Cash);
    public static void PlayDrinkSound()   => Task.Run(Drink);
    public static void PlayAlertTone()    => Task.Run(Alert);
    public static void PlayVIPSound()     => Task.Run(VIP);
    public static void PlayTickTone()     => Task.Run(() => Beep(880, 40));

    private static void Chill()
    {
        int[] notes = { 523, 587, 659, 523 };
        foreach (int n in notes) Beep(n, 180);
    }

    private static void BuildUp()
    {
        int[] notes = { 392, 440, 494, 523, 587 };
        foreach (int n in notes) Beep(n, 110);
    }

    private static void Peak()
    {
        int[] notes = { 659, 784, 880, 988, 880, 784 };
        foreach (int n in notes) Beep(n, 80);
    }

    private static void Drop()
    {
        // Deep bass drop simulation
        for (int f = 200; f >= 80; f -= 15) Beep(f, 30);
        Beep(60, 400);
        for (int f = 400; f <= 800; f += 60) Beep(f, 25);
    }

    private static void Cash()
    {
        // Coin register / ka-ching
        int[] notes = { 1047, 1319, 1568, 2093 };
        foreach (int n in notes) Beep(n, 60);
        Beep(2093, 200);
    }

    private static void Drink()
    {
        // Bottle pop + bubbles
        Beep(800, 40); Beep(1200, 30); Beep(900, 50); Beep(600, 60);
    }

    private static void Alert()
    {
        Beep(880, 100); Beep(660, 100); Beep(880, 100);
    }

    private static void VIP()
    {
        int[] notes = { 523, 659, 784, 1047, 1319 };
        foreach (int n in notes) Beep(n, 70);
        Beep(1568, 300);
    }

    private static void Beep(int freq, int ms)
    {
        try { Console.Beep(freq, ms); } catch { /* suppress on systems that don't support it */ }
    }
}
