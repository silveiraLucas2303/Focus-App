namespace Focus.Api;

public sealed class FocusData
{
    public List<FocusTask> Tasks { get; set; } = [];
    public List<TaskEvent> Events { get; set; } = [];
}

public sealed class FocusTask
{
    public Guid Id { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public DateOnly? PlannedDate { get; set; }
    public DateOnly? Deadline { get; set; }
    public string Priority { get; set; } = "low";
    public int? DurationMinutes { get; set; }
    public string Status { get; set; } = "pending";
    public bool Archived { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CompletedAt { get; set; }
}

public sealed class TaskEvent
{
    public Guid Id { get; set; }
    public Guid TaskId { get; set; }
    public string Type { get; set; } = "";
    public DateTimeOffset OccurredAt { get; set; }
    public DateOnly? PreviousDeadline { get; set; }
    public DateOnly? NewDeadline { get; set; }
}

public sealed record TaskInput(
    string? Title,
    string? Description,
    DateOnly? PlannedDate,
    DateOnly? Deadline,
    string? Priority,
    int? DurationMinutes);

public sealed record TaskDetails(FocusTask Task, IReadOnlyList<TaskEvent> Events);
public sealed record TodayItem(FocusTask Task, IReadOnlyList<string> Markers);
public sealed record TodayResult(
    DateOnly Date,
    IReadOnlyList<TodayItem> ForToday,
    IReadOnlyList<TodayItem> Completed,
    IReadOnlyList<TodayItem> Pending,
    IReadOnlyList<TodayItem> Upcoming,
    int CompletedCount,
    int TotalCount,
    int? Percent,
    int EstimatedMinutesRemaining,
    int WithoutEstimate);

public sealed class FocusException(string message, int statusCode = 400) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}
