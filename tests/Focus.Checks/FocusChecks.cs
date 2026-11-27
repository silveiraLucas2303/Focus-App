using Focus.Api;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Primitives;

public static class FocusChecks
{
    public static async Task Run()
    {
        var dir = Path.Combine(AppContext.BaseDirectory, "focus-checks-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "focus.json");
        try
        {
            var clock = new FixedClock(new DateTimeOffset(2026, 11, 25, 15, 0, 0, TimeSpan.Zero));
            var service = new FocusService(new FocusStore(path), clock);
            var d25 = new DateOnly(2026, 11, 25);
            var d26 = d25.AddDays(1);
            var d27 = d25.AddDays(2);
            var d29 = d25.AddDays(4);

            var due = await service.CreateAsync(new TaskInput("  Entregar trabalho  ", null, d26, d26, "high", 30));
            Check(due.Title == "Entregar trabalho" && due.Status == "pending" && !due.Archived, "criação e padrões");
            Check((await service.GetAsync(due.Id)).Events.Single().Type == "created", "evento de criação");
            await Reject(async () => await service.CreateAsync(new TaskInput(" ", null, null, null, null, null)), "título vazio");
            await Reject(async () => await service.CreateAsync(new TaskInput("Inválida", null, d25.AddDays(-1), null, null, null)), "data passada");
            await Reject(async () => await service.CreateAsync(new TaskInput("Inválida", null, d27, d26, null, null)), "datas incoerentes");
            await Reject(async () => await service.CreateAsync(new TaskInput("Inválida", null, null, null, null, 0)), "duração inválida");

            var overdue = await service.CreateAsync(new TaskInput("Prazo vencido", null, null, d25, "medium", null));
            var replan = await service.CreateAsync(new TaskInput("Replanejar", null, d25, d29, "low", null));
            var upcoming = await service.CreateAsync(new TaskInput("Próximo prazo", null, null, d27, "high", null));
            var today2 = await service.CreateAsync(new TaskInput("Segunda tarefa", null, d26, d27, "medium", 45));
            await service.CreateAsync(new TaskInput("Sem estimativa", null, d26, null, "low", null));
            clock.UtcNow = new DateTimeOffset(2026, 11, 26, 15, 0, 0, TimeSpan.Zero);

            var day = await service.TodayAsync();
            Check(day.ForToday.Count == 3 && day.Pending.Count == 2 && day.Upcoming.Count == 1, "classificação exclusiva");
            Check(day.Pending.Any(i => i.Task.Id == overdue.Id && i.Markers.Contains("overdue")), "prazo vencido");
            Check(day.Pending.Any(i => i.Task.Id == replan.Id && i.Markers.Contains("replan")), "replanejamento");
            Check(day.Upcoming.Single().Task.Id == upcoming.Id, "próximos vencimentos");
            Check(day.EstimatedMinutesRemaining == 75 && day.WithoutEstimate == 1 && day.Percent == 0, "estimativa e progresso");

            await service.CompleteAsync(due.Id);
            await service.CompleteAsync(due.Id);
            Check((await service.GetAsync(due.Id)).Events.Count(e => e.Type == "completed") == 1, "conclusão idempotente");
            day = await service.TodayAsync();
            Check(day.CompletedCount == 1 && day.TotalCount == 3 && day.Percent == 33 && day.EstimatedMinutesRemaining == 45, "progresso após conclusão");
            clock.UtcNow = new DateTimeOffset(2026, 11, 27, 15, 0, 0, TimeSpan.Zero);
            Check(!(await service.TodayAsync()).Completed.Any(i => i.Task.Id == due.Id), "conclusão do dia anterior fora do plano");
            clock.UtcNow = new DateTimeOffset(2026, 11, 26, 15, 0, 0, TimeSpan.Zero);
            await Reject(async () => await service.UpdateAsync(due.Id, new TaskInput("Editar", null, d26, d26, "high", 30)), "concluída não editável");
            await service.ReopenAsync(due.Id);
            Check((await service.TodayAsync()).Percent == 0, "reabertura no progresso");

            await service.UpdateAsync(replan.Id, new TaskInput("Replanejar agora", null, d25, d29, "low", null));
            await Reject(async () => await service.UpdateAsync(replan.Id, new TaskInput("Inválida", null, d25.AddDays(-1), d29, "low", null)), "data passada nova");
            await service.UpdateAsync(replan.Id, new TaskInput("Replanejada", null, d26, d27, "low", null));
            var details = await service.GetAsync(replan.Id);
            Check(details.Events.Last().Type == "deadlineChanged" && details.Events.Last().PreviousDeadline == d29 && details.Events.Last().NewDeadline == d27, "histórico de prazo");

            await service.ArchiveAsync(today2.Id);
            Check((await service.TodayAsync()).TotalCount == 3, "arquivada fora dos cálculos");
            await service.RestoreAsync(today2.Id);
            Check((await service.TodayAsync()).TotalCount == 4, "restauração");
            var filtered = await service.ListAsync(new QueryCollection(new Dictionary<string, StringValues>
            {
                ["status"] = "pending", ["priority"] = "high", ["archived"] = "false"
            }));
            Check(filtered.Count == 2 && filtered.All(t => t.Priority == "high"), "filtros combinados");
            var byDeadline = await service.ListAsync(new QueryCollection(new Dictionary<string, StringValues>
            {
                ["dateField"] = "deadline", ["from"] = "2026-11-26", ["to"] = "2026-11-26"
            }));
            Check(byDeadline.Count == 1 && byDeadline[0].Id == due.Id, "intervalo inclusivo de prazo");

            var restarted = new FocusService(new FocusStore(path), clock);
            Check((await restarted.GetAsync(due.Id)).Task.Title == due.Title, "persistência após reinício");
            await restarted.DeleteAsync(due.Id);
            await Reject(async () => await restarted.GetAsync(due.Id), "exclusão definitiva");
            Check(!File.ReadAllText(path).Contains(due.Id.ToString(), StringComparison.OrdinalIgnoreCase), "exclusão do histórico");
            Console.WriteLine("Todos os testes de domínio e persistência passaram.");
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
            Directory.Delete(dir);
        }
    }

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("Falhou: " + name);
        Console.WriteLine("OK: " + name);
    }

    private static async Task Reject(Func<Task> action, string name)
    {
        try { await action(); }
        catch (FocusException) { Console.WriteLine("OK: rejeitou " + name); return; }
        throw new Exception("Falhou: deveria rejeitar " + name);
    }

    private sealed class FixedClock(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
