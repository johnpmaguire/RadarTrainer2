using System.Text.Json.Serialization;

namespace RadarTrainer.Models.Simulator;

// The editable chart as written in JSON. Positions are nautical miles: x east, y south.
public sealed class TrainingChart
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public double WidthNm { get; set; }
    public double HeightNm { get; set; }
    public List<ChartShape> Land { get; set; } = [];
    public List<ChartShape> Shoals { get; set; } = [];
    public List<ChartShape> Structures { get; set; } = [];
    public List<ChartMark> Marks { get; set; } = [];
    public List<ChartLabel> Labels { get; set; } = [];
}

public sealed class ChartShape
{
    public string Name { get; set; } = string.Empty;
    public List<double[]> Points { get; set; } = [];
}

public sealed class ChartMark
{
    public string Type { get; set; } = string.Empty;
    public double X { get; set; }
    public double Y { get; set; }
    public string Label { get; set; } = string.Empty;
    public double Strength { get; set; }
}

public sealed class ChartLabel
{
    public string Text { get; set; } = string.Empty;
    public double X { get; set; }
    public double Y { get; set; }
    public string Kind { get; set; } = string.Empty;
}

/// <summary>The chart after its outlines have been detailed, shared by the display and the radar model.</summary>
/// <param name="Soundings">Each is x, y, depth in metres, grid column and grid row.</param>
public sealed record ChartGeometry(
    double WidthNm,
    double HeightNm,
    List<double[][]> Land,
    List<double[][]> Shoals,
    List<double[][]> Structures,
    List<ChartMark> Marks,
    List<ChartLabel> Labels,
    List<double[]> Soundings)
{
    /// <summary>Points along every coast and structure as x, y and echo strength.</summary>
    [JsonIgnore]
    public List<double[]> CoastSamples { get; init; } = [];
}
