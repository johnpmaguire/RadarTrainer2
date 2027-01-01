using System.Text.Json.Serialization;

namespace RadarTrainer.Models.Simulator;

// All positions are nautical miles from the chart's top-left corner: x east, y south.
public sealed class RadarScenario
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ChartId { get; set; } = string.Empty;

    [JsonIgnore]
    public ChartGeometry Chart { get; set; } = default!;

    public double SpeedKnots { get; set; }
    public List<double[]> Route { get; set; } = [];
    public List<ScenarioTarget> Targets { get; set; } = [];
    public RainCell? Rain { get; set; }
    public double SeaClutterRadiusNm { get; set; }
}

public sealed class ScenarioTarget
{
    public string Name { get; set; } = string.Empty;
    public double X { get; set; }
    public double Y { get; set; }
    public double Strength { get; set; }
    public double RadiusNm { get; set; }
    // A speed of zero means a fixed target; X and Y are its starting position.
    public double CourseDegrees { get; set; }
    public double SpeedKnots { get; set; }
}

public sealed class RainCell
{
    public double X { get; set; }
    public double Y { get; set; }
    public double RadiusNm { get; set; }
}
