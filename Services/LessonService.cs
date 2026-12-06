using System.Net.Http.Json;
using RadarTrainer.Models;

namespace RadarTrainer.Services;

public sealed class LessonService(HttpClient httpClient)
{
    public async Task<CourseMap> GetCourseAsync(CancellationToken cancellationToken = default)
    {
        var course = await httpClient.GetFromJsonAsync<CourseMap>("data/course.json", cancellationToken);
        if (course is null || string.IsNullOrWhiteSpace(course.Id) ||
            string.IsNullOrWhiteSpace(course.Title) || course.Sections is null || course.Sections.Count == 0 ||
            course.Sections.Any(section => section is null || string.IsNullOrWhiteSpace(section.Title) ||
                section.Lessons is null ||
                section.Lessons.Any(item => item is null || string.IsNullOrWhiteSpace(item.Id) ||
                    string.IsNullOrWhiteSpace(item.Title) || item.Number <= 0)))
        {
            throw new InvalidDataException("The course map is empty or invalid.");
        }

        var lessons = course.Sections.SelectMany(section => section.Lessons).ToList();
        if (lessons.Count == 0)
        {
            throw new InvalidDataException("The course map must contain at least one lesson.");
        }

        if (lessons.Select(item => item.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count() != lessons.Count ||
            lessons.Select(item => item.Number).Distinct().Count() != lessons.Count)
        {
            throw new InvalidDataException("The course map contains duplicate lesson IDs or numbers.");
        }

        return course;
    }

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
