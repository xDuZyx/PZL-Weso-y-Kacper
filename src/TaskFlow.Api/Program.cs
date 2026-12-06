
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Models;
using TaskFlow.Api.Data;
using TaskFlow.Api.DTOs;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.ReferenceHandler =
        System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
});

var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

var app = builder.Build();

// Inicjalizacja bazy i przykładowych danych
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    await db.Database.MigrateAsync();
    await DatabaseSeeder.SeedAsync(db);
}

app.MapGet("/", () => Results.Ok(new
{
    application = "TaskFlow API",
    status = "running"
}));

// Pobieranie wszystkich projektów wraz z zadaniami
app.MapGet("/api/projects", async (AppDbContext db) =>
{
    var projects = await db.Projects
        .AsNoTracking()
        .Include(p => p.Tasks)
        .ToListAsync();

    return Results.Ok(projects);
});

// Pobieranie zadań danego projektu
app.MapGet("/api/projects/{projectId:guid}/tasks",
    async (Guid projectId, AppDbContext db) =>
{
    var projectExists = await db.Projects
        .AnyAsync(p => p.Id == projectId);

    if (!projectExists)
        return Results.NotFound("Nie znaleziono projektu.");

    var tasks = await db.TaskItems
        .AsNoTracking()
        .Where(t => t.ProjectId == projectId)
        .ToListAsync();

    return Results.Ok(tasks);
});

// Pobieranie zadania po ID
app.MapGet("/api/tasks/{id:guid}",
    async (Guid id, AppDbContext db) =>
{
    var task = await db.TaskItems
        .AsNoTracking()
        .Include(t => t.Comments)
        .FirstOrDefaultAsync(t => t.Id == id);

    return task is null
        ? Results.NotFound()
        : Results.Ok(task);
});

// Dodawanie zadania
app.MapPost("/api/tasks",
    async (CreateTaskItemDto dto, AppDbContext db) =>
{
    var projectExists = await db.Projects
        .AnyAsync(p => p.Id == dto.ProjectId);

    if (!projectExists)
        return Results.BadRequest("Projekt o podanym ID nie istnieje.");

    var task = new TaskItem
    {
        Title = dto.Title,
        Description = dto.Description,
        ProjectId = dto.ProjectId
    };

    db.TaskItems.Add(task);
    await db.SaveChangesAsync();

    return Results.Created($"/api/tasks/{task.Id}", task);
});

// Aktualizacja zadania
app.MapPut("/api/tasks/{id:guid}",
    async (Guid id, UpdateTaskItemDto dto, AppDbContext db) =>
{
    var task = await db.TaskItems.FindAsync(id);

    if (task is null)
        return Results.NotFound();

    task.Title = dto.Title;
    task.Description = dto.Description;
    task.Status = dto.Status;

    await db.SaveChangesAsync();

    return Results.Ok(task);
});

// Usuwanie zadania
app.MapDelete("/api/tasks/{id:guid}",
    async (Guid id, AppDbContext db) =>
{
    var task = await db.TaskItems.FindAsync(id);

    if (task is null)
        return Results.NotFound();

    db.TaskItems.Remove(task);
    await db.SaveChangesAsync();

    return Results.NoContent();
});

// Filtrowanie zadań według statusu
app.MapGet("/api/tasks/status/{status}",
    async (string status, AppDbContext db) =>
{
    if (!Enum.TryParse<TaskItemStatus>(status, true, out var parsedStatus))
        return Results.BadRequest("Nieprawidłowy status zadania.");

    var tasks = await db.TaskItems
        .AsNoTracking()
        .Where(t => t.Status == parsedStatus)
        .ToListAsync();

    return Results.Ok(tasks);
});

// Wyszukiwanie zadań po tytule
app.MapGet("/api/tasks/search",
    async (string term, AppDbContext db) =>
{
    var tasks = await db.TaskItems
        .AsNoTracking()
        .Where(t => t.Title.Contains(term))
        .ToListAsync();

    return Results.Ok(tasks);
});

// Liczba zadań w każdym projekcie
app.MapGet("/api/projects/task-counts",
    async (AppDbContext db) =>
{
    var counts = await db.Projects
        .AsNoTracking()
        .Select(p => new
        {
            ProjectId = p.Id,
            ProjectName = p.Name,
            TaskCount = p.Tasks.Count
        })
        .ToListAsync();

    return Results.Ok(counts);
});

app.Run();
