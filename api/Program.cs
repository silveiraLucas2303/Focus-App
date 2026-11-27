using Focus.Api;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:5050");
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IFocusStore, FocusStore>();
builder.Services.AddSingleton<FocusService>();
builder.Services.AddCors(options => options.AddPolicy("local", policy => policy
    .WithOrigins("http://localhost:4200", "http://127.0.0.1:4200")
    .AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();
app.UseCors("local");

static async Task<IResult> Handle(Func<Task<object?>> action)
{
    try
    {
        var value = await action();
        return value is null ? Results.NoContent() : Results.Json(value);
    }
    catch (FocusException ex)
    {
        return Results.Problem(ex.Message, statusCode: ex.StatusCode);
    }
}

app.MapGet("/api/health", () => Results.Json(new { status = "ok" }));
app.MapGet("/api/tasks", (HttpRequest request, FocusService service) =>
    Handle(async () => await service.ListAsync(request.Query)));
app.MapGet("/api/tasks/{id:guid}", (Guid id, FocusService service) =>
    Handle(async () => await service.GetAsync(id)));
app.MapPost("/api/tasks", (TaskInput input, FocusService service) =>
    Handle(async () => await service.CreateAsync(input)));
app.MapPut("/api/tasks/{id:guid}", (Guid id, TaskInput input, FocusService service) =>
    Handle(async () => await service.UpdateAsync(id, input)));
app.MapPost("/api/tasks/{id:guid}/complete", (Guid id, FocusService service) =>
    Handle(async () => await service.CompleteAsync(id)));
app.MapPost("/api/tasks/{id:guid}/reopen", (Guid id, FocusService service) =>
    Handle(async () => await service.ReopenAsync(id)));
app.MapPost("/api/tasks/{id:guid}/archive", (Guid id, FocusService service) =>
    Handle(async () => await service.ArchiveAsync(id)));
app.MapPost("/api/tasks/{id:guid}/restore", (Guid id, FocusService service) =>
    Handle(async () => await service.RestoreAsync(id)));
app.MapDelete("/api/tasks/{id:guid}", (Guid id, FocusService service) =>
    Handle(async () => await service.DeleteAsync(id)));
app.MapGet("/api/today", (FocusService service) =>
    Handle(async () => await service.TodayAsync()));

app.Run();

public partial class Program { }
