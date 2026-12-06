namespace RadarTrainer.Models;

public sealed class Lesson
{
    public string Id { get; set; } = string.Empty;
    public string CourseId { get; set; } = string.Empty;
    public int Number { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string LearningObjective { get; set; } = string.Empty;
    public List<LessonContentBlock> ContentBlocks { get; set; } = [];
    public KnowledgeCheck? KnowledgeCheck { get; set; }
    public List<KnowledgeCheck> KnowledgeChecks { get; set; } = [];
}

public sealed class LessonContentBlock
{
    public string Type { get; set; } = string.Empty;
    public string? Heading { get; set; }
    public string? Content { get; set; }
    public string? ImagePath { get; set; }
    public string? AltText { get; set; }
    public string? Caption { get; set; }
    public string? Title { get; set; }
    public string? NoteType { get; set; }
}

public sealed class KnowledgeCheck
{
    public string Title { get; set; } = "Knowledge Check";
    public string QuestionType { get; set; } = string.Empty;
    public string QuestionText { get; set; } = string.Empty;
    public List<KnowledgeCheckOption> Options { get; set; } = [];
    public int? CorrectAnswerId { get; set; }
    public List<int> CorrectAnswerIds { get; set; } = [];
    public string Explanation { get; set; } = string.Empty;
}

public sealed class KnowledgeCheckOption
{
    public int Id { get; set; }
    public string Text { get; set; } = string.Empty;
}
