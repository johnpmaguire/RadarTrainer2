using RadarTrainer.Models.Simulator;

namespace RadarTrainer.Services.Simulator;

public static class ChartBuilder
{
    public const double SampleSpacingNm = 0.025;

    private const double Roughness = 0.1;
    private const double SmallestSegmentNm = 0.06;
    private const double SoundingGridNm = 0.4;

    public static ChartGeometry Build(TrainingChart chart)
    {
        // A fixed seed gives the same coastline every time.
        var random = new Random(7);
        var land = chart.Land.Select(shape => Detail(shape.Points, random)).ToList();
        var shoals = chart.Shoals.Select(shape => Detail(shape.Points, random)).ToList();
        var structures = chart.Structures.Select(shape => shape.Points.ToArray()).ToList();

        var samples = new List<double[]>();
        foreach (var polygon in land)
        {
            AddSamples(samples, [.. polygon, polygon[0]], () => 0.82 + random.NextDouble() * 0.18);
        }

        foreach (var line in structures)
        {
            AddSamples(samples, line, () => 1);
        }

        return new ChartGeometry(
            chart.WidthNm, chart.HeightNm, land, shoals, structures, chart.Marks, chart.Labels,
            Soundings(chart, land, shoals, samples, random))
        {
            CoastSamples = samples
        };
    }

    public static bool Contains(double[][] polygon, double x, double y)
    {
        var inside = false;
        for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
        {
            if (polygon[i][1] > y != polygon[j][1] > y &&
                x < (polygon[j][0] - polygon[i][0]) * (y - polygon[i][1]) / (polygon[j][1] - polygon[i][1]) + polygon[i][0])
            {
                inside = !inside;
            }
        }

        return inside;
    }

    // Turns a few editable points into a natural-looking outline. The original points are kept.
    private static double[][] Detail(List<double[]> points, Random random)
    {
        var result = new List<double[]>();

        void Split(double[] from, double[] to)
        {
            var dx = to[0] - from[0];
            var dy = to[1] - from[1];
            var length = Math.Sqrt(dx * dx + dy * dy);
            if (length < SmallestSegmentNm)
            {
                result.Add([Math.Round(from[0], 3), Math.Round(from[1], 3)]);
                return;
            }

            var offset = (random.NextDouble() * 2 - 1) * Roughness;
            double[] middle = [(from[0] + to[0]) / 2 - dy * offset, (from[1] + to[1]) / 2 + dx * offset];
            Split(from, middle);
            Split(middle, to);
        }

        for (var i = 0; i < points.Count; i++)
        {
            Split(points[i], points[(i + 1) % points.Count]);
        }

        return [.. result];
    }

    private static void AddSamples(List<double[]> samples, double[][] line, Func<double> strength)
    {
        var next = 0.0;
        for (var i = 1; i < line.Length; i++)
        {
            var dx = line[i][0] - line[i - 1][0];
            var dy = line[i][1] - line[i - 1][1];
            var length = Math.Sqrt(dx * dx + dy * dy);
            for (; next < length; next += SampleSpacingNm)
            {
                samples.Add([line[i - 1][0] + dx * next / length, line[i - 1][1] + dy * next / length, strength()]);
            }

            next -= length;
        }
    }

    // Invented depths that deepen away from the shore and shallow over the banks.
    private static List<double[]> Soundings(
        TrainingChart chart, List<double[][]> land, List<double[][]> shoals, List<double[]> samples, Random random)
    {
        var nearbyCoast = samples.Where((_, index) => index % 8 == 0).ToList();
        var soundings = new List<double[]>();
        for (var row = 0; row * SoundingGridNm < chart.HeightNm; row++)
        {
            for (var column = 0; column * SoundingGridNm < chart.WidthNm; column++)
            {
                var x = (column + random.NextDouble() * 0.6) * SoundingGridNm;
                var y = (row + random.NextDouble() * 0.6) * SoundingGridNm;
                if (land.Any(polygon => Contains(polygon, x, y)))
                {
                    continue;
                }

                var nearest = double.MaxValue;
                foreach (var point in nearbyCoast)
                {
                    nearest = Math.Min(nearest, (point[0] - x) * (point[0] - x) + (point[1] - y) * (point[1] - y));
                }

                var depth = shoals.Any(polygon => Contains(polygon, x, y))
                    ? 2 + random.Next(4)
                    : Math.Min(48, 2 + Math.Sqrt(nearest) * 18) + random.Next(4);
                soundings.Add([Math.Round(x, 3), Math.Round(y, 3), Math.Round(depth), column, row]);
            }
        }

        return soundings;
    }
}
