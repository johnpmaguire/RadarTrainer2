using RadarTrainer.Models.Simulator;

namespace RadarTrainer.Services.Simulator;

// A deliberately simplified model for teaching the effect of the controls. It is not radar physics.
public sealed class RadarSimulationEngine
{
    private const double ShadowDepthNm = 0.08;
    private const double CoastRadiusNm = 0.017;

    public void Advance(RadarScenario scenario, SimulatorState state, double realSeconds)
    {
        if (!state.IsRunning)
        {
            return;
        }

        var duration = RouteLength(scenario) / scenario.SpeedKnots * 3600;
        state.ElapsedSeconds = Math.Min(duration, state.ElapsedSeconds + realSeconds * state.TimeScale);
        if (state.ElapsedSeconds >= duration)
        {
            state.IsRunning = false;
        }
    }

    public RadarPicture BuildPicture(RadarScenario scenario, SimulatorState state)
    {
        var travelled = state.ElapsedSeconds / 3600 * scenario.SpeedKnots;
        var (x, y, heading) = Locate(scenario, travelled);
        var range = state.RangeNm;

        return new RadarPicture(
            x, y, heading, range,
            RingSpacingNm: range <= 0.5 ? range / 2 : range / 3,
            state.IsTransmitting,
            state.IsRunning,
            Arrived: travelled >= RouteLength(scenario) - 1e-6,
            state.IsTransmitting ? BuildEchoes(scenario, state, x, y) : []);
    }

    private static double[] BuildEchoes(RadarScenario scenario, SimulatorState state, double x, double y)
    {
        // Covers the corners of a wide display as well as the outer range ring.
        var limit = state.RangeNm * 2;
        var threshold = 0.9 - state.Gain * 0.009;
        var seaPenalty = state.SeaClutter / 100.0 * 0.75;
        var rainPenalty = state.RainClutter / 100.0;
        var seaRadius = scenario.SeaClutterRadiusNm;
        var echoes = new List<double>();

        // Clutter and noise change every few seconds, but repeat after a restart.
        var random = new Random((int)(state.ElapsedSeconds / 25) + 1);

        // Land hides whatever lies behind it on the same bearing.
        var nearestLand = new double[360];
        Array.Fill(nearestLand, double.MaxValue);
        foreach (var point in scenario.Coast)
        {
            var distance = Distance(point[0] - x, point[1] - y);
            var bin = Bearing(point[0] - x, point[1] - y);
            var halfWidth = (int)Math.Ceiling(Math.Atan2(CoastRadiusNm, distance) * 180 / Math.PI);
            for (var offset = -halfWidth; offset <= halfWidth; offset++)
            {
                var index = (bin + offset + 360) % 360;
                nearestLand[index] = Math.Min(nearestLand[index], distance);
            }
        }

        void Add(double echoX, double echoY, double strength, double radius, double rainLoss)
        {
            var distance = Distance(echoX - x, echoY - y);
            if (distance > limit || distance > nearestLand[Bearing(echoX - x, echoY - y)] + ShadowDepthNm)
            {
                return;
            }

            if (distance < seaRadius)
            {
                strength -= seaPenalty * (1 - distance / seaRadius);
            }

            strength -= rainLoss;
            if (strength >= threshold)
            {
                echoes.AddRange([Math.Round(echoX, 3), Math.Round(echoY, 3), Math.Round(Math.Min(1, strength), 2), radius]);
            }
        }

        foreach (var point in scenario.Coast)
        {
            Add(point[0], point[1], point[2], CoastRadiusNm, rainPenalty * 0.2);
        }

        foreach (var target in scenario.Targets)
        {
            Add(target.X, target.Y, target.Strength, target.RadiusNm, rainPenalty * 0.25);
        }

        if (scenario.Rain is { } rain)
        {
            var rainRandom = new Random((int)(state.ElapsedSeconds / 25) + 2);
            for (var i = 0; i < 260; i++)
            {
                var (dx, dy) = RandomOffset(rainRandom, rain.RadiusNm);
                Add(rain.X + dx, rain.Y + dy, 0.35 + rainRandom.NextDouble() * 0.4, 0.022, rainPenalty * 0.75);
            }
        }

        for (var i = 0; i < 220; i++)
        {
            var (dx, dy) = RandomOffset(random, seaRadius);
            var closeness = 1 - Distance(dx, dy) / seaRadius;
            Add(x + dx, y + dy, 0.3 + closeness * (0.35 + random.NextDouble() * 0.3), 0.007, rainPenalty * 0.2);
        }

        // Too much gain fills the picture with receiver noise.
        for (var i = 0; i < (state.Gain - 65) * 30; i++)
        {
            var (dx, dy) = RandomOffset(random, state.RangeNm * 1.5);
            echoes.AddRange([
                Math.Round(x + dx, 3), Math.Round(y + dy, 3),
                0.3 + Math.Round(random.NextDouble() * 0.3, 2), state.RangeNm * 0.007]);
        }

        return [.. echoes];
    }

    private static (double X, double Y, double Heading) Locate(RadarScenario scenario, double travelled)
    {
        var route = scenario.Route;
        for (var i = 1; ; i++)
        {
            var dx = route[i][0] - route[i - 1][0];
            var dy = route[i][1] - route[i - 1][1];
            var length = Distance(dx, dy);
            if (travelled <= length || i == route.Count - 1)
            {
                var fraction = length == 0 ? 0 : Math.Min(1, travelled / length);
                var heading = (Math.Atan2(dx, -dy) * 180 / Math.PI + 360) % 360;
                return (route[i - 1][0] + dx * fraction, route[i - 1][1] + dy * fraction, heading);
            }

            travelled -= length;
        }
    }

    private static double RouteLength(RadarScenario scenario) =>
        scenario.Route.Zip(scenario.Route.Skip(1), (from, to) => Distance(to[0] - from[0], to[1] - from[1])).Sum();

    private static (double X, double Y) RandomOffset(Random random, double radius)
    {
        var angle = random.NextDouble() * Math.Tau;
        var distance = Math.Sqrt(random.NextDouble()) * radius;
        return (Math.Cos(angle) * distance, Math.Sin(angle) * distance);
    }

    private static double Distance(double dx, double dy) => Math.Sqrt(dx * dx + dy * dy);

    private static int Bearing(double dx, double dy) => ((int)(Math.Atan2(dx, -dy) * 180 / Math.PI) + 360) % 360;
}
