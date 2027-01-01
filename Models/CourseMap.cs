namespace RadarTrainer.Models;

public sealed class CourseMap
{
    public string Id { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<CourseSection> Sections { get; set; } = [];

    public string LessonLabel(CourseLesson lesson)
    {
        for (var sectionIndex = 0; sectionIndex < Sections.Count; sectionIndex++)
        {
            var lessonIndex = Sections[sectionIndex].Lessons.IndexOf(lesson);
            if (lessonIndex >= 0)
            {
                return $"{sectionIndex + 1}-{lessonIndex + 1}";
            }
        }

        throw new ArgumentException("The lesson is not in this course.", nameof(lesson));
    }
}

public sealed class CourseSection
{
    public string Title { get; set; } = string.Empty;
    public List<CourseLesson> Lessons { get; set; } = [];
    // Used by a section that links to a page instead of listing lessons.
    public string? Url { get; set; }
    public string? LinkTitle { get; set; }
}

public sealed class CourseLesson
{
    public string Id { get; set; } = string.Empty;
    public int Number { get; set; }
    public string Title { get; set; } = string.Empty;
}
