using RadarTrainer.Models.Simulator;

namespace RadarTrainer.Services.Simulator;

// A deliberately simplified model for teaching the effect of the controls. It is not radar physics.
public sealed class RadarSimulationEngine
{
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

        var arrived = travelled >= RouteLength(scenario) - 1e-6;
        TargetTrack? track = null;
        var echoes = state.IsTransmitting
            ? BuildEchoes(scenario, state, x, y, (target, targetX, targetY) =>
                track = Track(target, targetX, targetY, x, y, heading, arrived ? 0 : scenario.SpeedKnots))
            : [];

        return new RadarPicture(
            x, y, heading, range,
            RingSpacingNm: range <= 0.5 ? range / 2 : range / 3,
            state.IsTransmitting,
            state.IsRunning,
            arrived,
            echoes,
            track);
    }

    // Ideal values from the scenario itself; a real radar estimates them from repeated, imperfect plots.
    private static TargetTrack Track(
        ScenarioTarget target, double targetX, double targetY, double x, double y, double heading, double speedKnots)
    {
        var (targetEast, targetSouth) = Velocity(target.CourseDegrees, target.SpeedKnots);
        var (ownEast, ownSouth) = Velocity(heading, speedKnots);
        var east = targetX - x;
        var south = targetY - y;
        var relativeEast = targetEast - ownEast;
        var relativeSouth = targetSouth - ownSouth;
        var relativeSpeedSquared = relativeEast * relativeEast + relativeSouth * relativeSouth;
        var hours = relativeSpeedSquared < 1e-9
            ? 0
            : -(east * relativeEast + south * relativeSouth) / relativeSpeedSquared;
        var closest = Math.Max(0, hours);

        return new TargetTrack(
            target.Name, targetX, targetY, target.CourseDegrees, target.SpeedKnots,
            CpaNm: Distance(east + relativeEast * closest, south + relativeSouth * closest),
            TcpaSeconds: hours < 0 ? null : hours * 3600);
    }

    private static (double East, double South) Velocity(double courseDegrees, double speedKnots)
    {
        var radians = courseDegrees * Math.PI / 180;
        return (Math.Sin(radians) * speedKnots, -Math.Cos(radians) * speedKnots);
    }

    private static double[] BuildEchoes(
        RadarScenario scenario, SimulatorState state, double x, double y,
        Action<ScenarioTarget, double, double> onMovingTargetDetected)
    {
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

        // Longer ranges need less coastline detail and larger marks to stay visible.
        var samples = scenario.Chart.CoastSamples;
        var stride = Math.Max(1, (int)Math.Round(state.RangeNm * 0.008 / ChartBuilder.SampleSpacingNm));
        var coastRadius = Math.Max(0.017, state.RangeNm * 0.006);
        var shadowDepth = Math.Max(0.08, state.RangeNm * 0.02);
        var coast = new List<double[]>();
        for (var i = 0; i < samples.Count; i += stride)
        {
            var point = samples[i];
            var distance = Distance(point[0] - x, point[1] - y);
            if (distance > state.RangeNm)
            {
                continue;
            }

            coast.Add(point);
            var bin = Bearing(point[0] - x, point[1] - y);
            var halfWidth = (int)Math.Ceiling(Math.Atan2(coastRadius, distance) * 180 / Math.PI);
            for (var offset = -halfWidth; offset <= halfWidth; offset++)
            {
                var index = (bin + offset + 360) % 360;
                nearestLand[index] = Math.Min(nearestLand[index], distance);
            }
        }

        bool Add(double echoX, double echoY, double strength, double radius, double rainLoss)
        {
            var distance = Distance(echoX - x, echoY - y);
            if (distance > state.RangeNm || distance > nearestLand[Bearing(echoX - x, echoY - y)] + shadowDepth)
            {
                return false;
            }

            if (distance < seaRadius)
            {
                strength -= seaPenalty * (1 - distance / seaRadius);
            }

            strength -= rainLoss;
            if (strength < threshold)
            {
                return false;
            }

            echoes.AddRange([Math.Round(echoX, 3), Math.Round(echoY, 3), Math.Round(Math.Min(1, strength), 2), radius]);
            return true;
        }

        foreach (var point in coast)
        {
            Add(point[0], point[1], point[2], coastRadius, rainPenalty * 0.2);
        }

        foreach (var mark in scenario.Chart.Marks)
        {
            Add(mark.X, mark.Y, mark.Strength, Math.Max(0.015, state.RangeNm * 0.008), rainPenalty * 0.25);
        }

        foreach (var target in scenario.Targets)
        {
            var (east, south) = Velocity(target.CourseDegrees, target.SpeedKnots);
            var targetX = target.X + east * state.ElapsedSeconds / 3600;
            var targetY = target.Y + south * state.ElapsedSeconds / 3600;
            var radius = Math.Max(target.RadiusNm, state.RangeNm * 0.009);
            if (Add(targetX, targetY, target.Strength, radius, rainPenalty * 0.25) && target.SpeedKnots > 0)
            {
                onMovingTargetDetected(target, targetX, targetY);
            }
        }

        if (scenario.Rain is { } rain)
        {
            var rainRandom = new Random((int)(state.ElapsedSeconds / 25) + 2);
            for (var i = 0; i < 260; i++)
            {
                var (dx, dy) = RandomOffset(rainRandom, rain.RadiusNm);
                Add(rain.X + dx, rain.Y + dy, 0.35 + rainRandom.NextDouble() * 0.4, Math.Max(0.022, state.RangeNm * 0.008), rainPenalty * 0.75);
            }
        }

        for (var i = 0; i < 220; i++)
        {
            var (dx, dy) = RandomOffset(random, seaRadius);
            var closeness = 1 - Distance(dx, dy) / seaRadius;
            Add(x + dx, y + dy, 0.3 + closeness * (0.35 + random.NextDouble() * 0.3), 0.007, rainPenalty * 0.2);
        }

        // Too much gain fills the picture with receiver noise.
        for (var i = 0; i < (state.Gain - 65) * 13; i++)
        {
            var (dx, dy) = RandomOffset(random, state.RangeNm);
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
