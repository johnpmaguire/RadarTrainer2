namespace RadarTrainer.Models.Simulator;

public sealed class SimulatorState
{
    public static readonly double[] Ranges = [0.25, 0.5, 0.75, 1.5, 3];

    public double ElapsedSeconds { get; set; }
    public bool IsRunning { get; set; }
    public int TimeScale { get; set; } = 10;
    public bool IsTransmitting { get; set; } = true;
    public double RangeNm { get; set; } = 1.5;
    public int Gain { get; set; } = 55;
    public int SeaClutter { get; set; } = 20;
    public int RainClutter { get; set; }
}

/// <summary>What the display should show at one moment.</summary>
/// <param name="Echoes">Repeating groups of x, y, intensity and radius.</param>
public sealed record RadarPicture(
    double X,
    double Y,
    double Heading,
    double RangeNm,
    double RingSpacingNm,
    bool Transmitting,
    bool Running,
    bool Arrived,
    double[] Echoes);
