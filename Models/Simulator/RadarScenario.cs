namespace RadarTrainer.Models.Simulator;

// All positions are nautical miles from the chart's top-left corner: x east, y south.
public sealed class RadarScenario
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ScenarioChart Chart { get; set; } = new();
    public double SpeedKnots { get; set; }
    public List<double[]> Route { get; set; } = [];
    public List<ScenarioTarget> Targets { get; set; } = [];
    public RainCell? Rain { get; set; }
    public double SeaClutterRadiusNm { get; set; }

    /// <summary>Coastline echoes as [x, y, strength], with strength from 0 to 1.</summary>
    public List<double[]> Coast { get; set; } = [];
}

public sealed class ScenarioChart
{
    public string Image { get; set; } = string.Empty;
    public double WidthNm { get; set; }
    public double HeightNm { get; set; }
}

public sealed class ScenarioTarget
{
    public string Name { get; set; } = string.Empty;
    public double X { get; set; }
    public double Y { get; set; }
    public double Strength { get; set; }
    public double RadiusNm { get; set; }
}

public sealed class RainCell
{
    public double X { get; set; }
    public double Y { get; set; }
    public double RadiusNm { get; set; }
}
