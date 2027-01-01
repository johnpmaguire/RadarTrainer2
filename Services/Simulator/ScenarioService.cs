using System.Net.Http.Json;
using RadarTrainer.Models.Simulator;

namespace RadarTrainer.Services.Simulator;

public sealed class ScenarioService(HttpClient httpClient)
{
    public async Task<RadarScenario> GetScenarioAsync(string scenarioId, CancellationToken cancellationToken = default)
    {
        var scenario = await httpClient.GetFromJsonAsync<RadarScenario>(
            $"data/scenarios/{Uri.EscapeDataString(scenarioId)}.json", cancellationToken);

        if (scenario is null || scenario.Chart is null || string.IsNullOrWhiteSpace(scenario.Chart.Image) ||
            scenario.Chart.WidthNm <= 0 || scenario.Chart.HeightNm <= 0 || scenario.SpeedKnots <= 0 ||
            scenario.Route is null || scenario.Route.Count < 2 || scenario.Route.Any(point => point is not { Length: 2 }) ||
            scenario.Coast is null || scenario.Coast.Any(point => point is not { Length: 3 }) ||
            scenario.Targets is null)
        {
            throw new InvalidDataException($"Scenario '{scenarioId}' is empty or invalid.");
        }

        return scenario;
    }
}
