using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace Focus.Api;

public sealed class FocusService(IFocusStore store, TimeProvider clock)
{
    private static readonly TimeZoneInfo Zone = ResolveZone();

    private static TimeZoneInfo ResolveZone()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");
        }
    }

    private DateTimeOffset Now => clock.GetUtcNow();
    private DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(Now, Zone).DateTime);

    public Task<List<FocusTask>> ListAsync(IQueryCollection query)
    {
        var status = query["status"].ToString();
        var priority = query["priority"].ToString();
        var archivedText = query["archived"].ToString();
        var dateField = query["dateField"].ToString();
        var from = ParseDate(query["from"].ToString(), "Data inicial");
        var to = ParseDate(query["to"].ToString(), "Data final");
        if (status is not ("" or "all" or "pending" or "completed"))
            throw new FocusException("Filtro de status inválido.");
        if (priority is not ("" or "all" or "low" or "medium" or "high"))
            throw new FocusException("Filtro de prioridade inválido.");
        if (archivedText is not ("" or "false" or "true"))
            throw new FocusException("Filtro de arquivamento inválido.");
        if (dateField is not ("" or "plannedDate" or "deadline"))
            throw new FocusException("Tipo de data inválido.");
        if (from > to) throw new FocusException("A data inicial deve ser anterior à final.");
        var archived = archivedText == "true";
        return store.ReadAsync(data => Sort(data.Tasks.Where(task =>
            task.Archived == archived &&
            (status is "" or "all" || task.Status == status) &&
            (priority is "" or "all" || task.Priority == priority) &&
            (from is null && to is null || InRange(dateField == "deadline" ? task.Deadline : task.PlannedDate, from, to))
        )).ToList());
    }

    private static bool InRange(DateOnly? value, DateOnly? from, DateOnly? to) =>
        value is not null && (from is null || value >= from) && (to is null || value <= to);

    private static DateOnly? ParseDate(string value, string label)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return date;
        throw new FocusException($"{label} inválida.");
    }

    public Task<TaskDetails> GetAsync(Guid id) => store.ReadAsync(data =>
        new TaskDetails(Find(data, id), data.Events.Where(e => e.TaskId == id)
            .OrderBy(e => e.OccurredAt).ThenBy(e => e.Id).ToList()));

    public Task<FocusTask> CreateAsync(TaskInput input)
    {
        var today = Today;
        var now = Now;
        var clean = Validate(input, null, today);
        return store.WriteAsync(data =>
        {
            var task = new FocusTask
            {
                Id = Guid.NewGuid(), Title = clean.Title!, Description = clean.Description,
                PlannedDate = clean.PlannedDate, Deadline = clean.Deadline,
                Priority = clean.Priority!, DurationMinutes = clean.DurationMinutes,
                CreatedAt = now
            };
            data.Tasks.Add(task);
            AddEvent(data, task.Id, "created", now);
            return task;
        });
    }

    public Task<FocusTask> UpdateAsync(Guid id, TaskInput input)
    {
        var today = Today;
        var now = Now;
        return store.WriteAsync(data =>
        {
            var task = Find(data, id);
            RequireEditable(task);
            var clean = Validate(input, task, today);
            var oldDeadline = task.Deadline;
            task.Title = clean.Title!;
            task.Description = clean.Description;
            task.PlannedDate = clean.PlannedDate;
            task.Deadline = clean.Deadline;
            task.Priority = clean.Priority!;
            task.DurationMinutes = clean.DurationMinutes;
            if (oldDeadline != task.Deadline)
                AddEvent(data, id, "deadlineChanged", now, oldDeadline, task.Deadline);
            return task;
        });
    }

    public Task<FocusTask> CompleteAsync(Guid id)
    {
        var now = Now;
        return store.WriteAsync(data =>
        {
            var task = Find(data, id);
            if (task.Archived) throw new FocusException("Restaure a tarefa antes de concluí-la.", 409);
            if (task.Status == "completed") return task;
            task.Status = "completed";
            task.CompletedAt = now;
            AddEvent(data, id, "completed", now);
            return task;
        });
    }

    public Task<FocusTask> ReopenAsync(Guid id)
    {
        var now = Now;
        return store.WriteAsync(data =>
        {
            var task = Find(data, id);
            if (task.Archived) throw new FocusException("Restaure a tarefa antes de reabri-la.", 409);
            if (task.Status != "completed") throw new FocusException("A tarefa já está pendente.", 409);
            task.Status = "pending";
            task.CompletedAt = null;
            AddEvent(data, id, "reopened", now);
            return task;
        });
    }

    public Task<FocusTask> ArchiveAsync(Guid id)
    {
        var now = Now;
        return store.WriteAsync(data =>
        {
            var task = Find(data, id);
            if (task.Archived) throw new FocusException("A tarefa já está arquivada.", 409);
            task.Archived = true;
            AddEvent(data, id, "archived", now);
            return task;
        });
    }

    public Task<FocusTask> RestoreAsync(Guid id)
    {
        var now = Now;
        return store.WriteAsync(data =>
        {
            var task = Find(data, id);
            if (!task.Archived) throw new FocusException("A tarefa não está arquivada.", 409);
            task.Archived = false;
            AddEvent(data, id, "restored", now);
            return task;
        });
    }

    public Task<object?> DeleteAsync(Guid id) => store.WriteAsync<object?>(data =>
    {
        var task = Find(data, id);
        data.Tasks.Remove(task);
        data.Events.RemoveAll(e => e.TaskId == id);
        return null;
    });

    public Task<TodayResult> TodayAsync()
    {
        var today = Today;
        return store.ReadAsync(data =>
        {
            var forToday = new List<TodayItem>();
            var completed = new List<TodayItem>();
            var pending = new List<TodayItem>();
            var upcoming = new List<TodayItem>();
            foreach (var task in data.Tasks.Where(t => !t.Archived))
            {
                if (task.Status == "completed")
                {
                    if ((task.PlannedDate == today || task.Deadline == today) &&
                        task.CompletedAt is not null &&
                        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(task.CompletedAt.Value, Zone).DateTime) == today)
                        completed.Add(new TodayItem(task, Markers(task, today)));
                    continue;
                }
                var item = new TodayItem(task, Markers(task, today));
                if (task.Deadline < today) pending.Add(item);
                else if (task.PlannedDate == today || task.Deadline == today) forToday.Add(item);
                else if (task.PlannedDate < today) pending.Add(item);
                else if (task.Deadline > today && task.Deadline <= today.AddDays(3)) upcoming.Add(item);
            }
            var total = forToday.Count + completed.Count;
            return new TodayResult(today, SortItems(forToday), SortItems(completed),
                SortItems(pending), SortItems(upcoming), completed.Count, total,
                total == 0 ? null : (int)Math.Round(100.0 * completed.Count / total, MidpointRounding.AwayFromZero),
                forToday.Sum(i => i.Task.DurationMinutes ?? 0),
                forToday.Count(i => i.Task.DurationMinutes is null));
        });
    }

    private static IReadOnlyList<string> Markers(FocusTask task, DateOnly today)
    {
        var markers = new List<string>();
        if (task.Deadline < today) markers.Add("overdue");
        else if (task.Deadline == today) markers.Add("dueToday");
        else if (task.Deadline > today && task.Deadline <= today.AddDays(3)) markers.Add("dueSoon");
        if (task.PlannedDate < today) markers.Add("replan");
        return markers;
    }

    private static IReadOnlyList<TodayItem> SortItems(IEnumerable<TodayItem> items) =>
        items.OrderBy(i => PriorityRank(i.Task.Priority))
            .ThenBy(i => i.Task.Deadline ?? DateOnly.MaxValue)
            .ThenBy(i => i.Task.CreatedAt).ThenBy(i => i.Task.Id).ToList();

    private static IEnumerable<FocusTask> Sort(IEnumerable<FocusTask> tasks) =>
        tasks.OrderBy(t => PriorityRank(t.Priority)).ThenBy(t => t.Deadline ?? DateOnly.MaxValue)
            .ThenBy(t => t.CreatedAt).ThenBy(t => t.Id);

    private static int PriorityRank(string priority) => priority switch
    {
        "high" => 0, "medium" => 1, _ => 2
    };

    private static FocusTask Find(FocusData data, Guid id) =>
        data.Tasks.FirstOrDefault(t => t.Id == id) ?? throw new FocusException("Tarefa não encontrada.", 404);

    private static void RequireEditable(FocusTask task)
    {
        if (task.Archived) throw new FocusException("Restaure a tarefa antes de editá-la.", 409);
        if (task.Status != "pending") throw new FocusException("Reabra a tarefa antes de editá-la.", 409);
    }

    private static TaskInput Validate(TaskInput input, FocusTask? current, DateOnly today)
    {
        var title = input.Title?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > 150)
            throw new FocusException("O título deve ter entre 1 e 150 caracteres.");
        if (input.Description?.Length > 10_000)
            throw new FocusException("A descrição deve ter no máximo 10.000 caracteres.");
        var priority = input.Priority ?? "low";
        if (priority is not ("low" or "medium" or "high"))
            throw new FocusException("Prioridade inválida.");
        if (input.DurationMinutes is <= 0)
            throw new FocusException("A duração deve ser um número inteiro positivo de minutos.");
        if (input.PlannedDate is not null && input.PlannedDate < today &&
            (current is null || input.PlannedDate != current.PlannedDate))
            throw new FocusException("Uma nova data planejada não pode estar no passado.");
        if (input.Deadline is not null && input.Deadline < today &&
            (current is null || input.Deadline != current.Deadline))
            throw new FocusException("Um novo prazo não pode estar no passado.");
        if (input.PlannedDate > input.Deadline)
            throw new FocusException("A data planejada não pode ser posterior ao prazo.");
        return input with { Title = title, Description = string.IsNullOrEmpty(input.Description) ? null : input.Description, Priority = priority };
    }

    private static void AddEvent(FocusData data, Guid taskId, string type, DateTimeOffset at,
        DateOnly? previousDeadline = null, DateOnly? newDeadline = null) =>
        data.Events.Add(new TaskEvent
        {
            Id = Guid.NewGuid(), TaskId = taskId, Type = type, OccurredAt = at,
            PreviousDeadline = previousDeadline, NewDeadline = newDeadline
        });
}
