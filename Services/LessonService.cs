using System.Net.Http.Json;
using RadarTrainer.Models;

namespace RadarTrainer.Services;

public sealed class LessonService(HttpClient httpClient)
{
    public async Task<Lesson> GetLessonAsync(string lessonId, CancellationToken cancellationToken = default)
    {
        using var response = await httpClient.GetAsync(
            $"data/lessons/{Uri.EscapeDataString(lessonId)}.json",
            cancellationToken);
        response.EnsureSuccessStatusCode();

        var lesson = await response.Content.ReadFromJsonAsync<Lesson>(cancellationToken: cancellationToken);
        return lesson ?? throw new InvalidDataException($"Lesson '{lessonId}' contained no data.");
    }
}
