using System.Net.Http.Json;
using RadarTrainer.Models.Simulator;

namespace RadarTrainer.Services.Simulator;

public sealed class ScenarioService(HttpClient httpClient)
{
    public async Task<RadarScenario> GetScenarioAsync(string scenarioId, CancellationToken cancellationToken = default)
    {
        var scenario = await httpClient.GetFromJsonAsync<RadarScenario>(
            $"data/scenarios/{Uri.EscapeDataString(scenarioId)}.json", cancellationToken);

        if (scenario is null || string.IsNullOrWhiteSpace(scenario.ChartId) || scenario.SpeedKnots <= 0 ||
            !ArePoints(scenario.Route, 2) || scenario.Targets is null)
        {
            throw new InvalidDataException($"Scenario '{scenarioId}' is empty or invalid.");
        }

        var chart = await httpClient.GetFromJsonAsync<TrainingChart>(
            $"data/charts/{Uri.EscapeDataString(scenario.ChartId)}.json", cancellationToken);

        if (chart is null || chart.WidthNm <= 0 || chart.HeightNm <= 0 ||
            chart.Land is null || chart.Land.Count == 0 || chart.Land.Any(shape => !ArePoints(shape?.Points, 3)) ||
            chart.Shoals is null || chart.Shoals.Any(shape => !ArePoints(shape?.Points, 3)) ||
            chart.Structures is null || chart.Structures.Any(shape => !ArePoints(shape?.Points, 2)) ||
            chart.Marks is null || chart.Labels is null)
        {
            throw new InvalidDataException($"Chart '{scenario.ChartId}' is empty or invalid.");
        }

        scenario.Chart = ChartBuilder.Build(chart);
        return scenario;
    }

    private static bool ArePoints(List<double[]>? points, int minimum) =>
        points is not null && points.Count >= minimum && points.All(point => point is { Length: 2 });
}
