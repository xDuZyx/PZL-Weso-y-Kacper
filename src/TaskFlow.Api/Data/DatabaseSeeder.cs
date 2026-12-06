
using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Models;

namespace TaskFlow.Api.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Projects.AnyAsync())
            return;

        var project = new Project
        {
            Name = "TaskFlow Demo",
            Description = "Przykładowy projekt do testowania API"
        };

        var task = new TaskItem
        {
            Title = "Przygotować dokumentację",
            Description = "Uzupełnić README projektu",
            Status = TaskItemStatus.InProgress,
            ProjectId = project.Id
        };

        var comment = new Comment
        {
            Content = "Przykładowy komentarz do zadania",
            Author = "Demo User",
            TaskItemId = task.Id
        };

        project.Tasks.Add(task);
        task.Comments.Add(comment);

        db.Projects.Add(project);
        await db.SaveChangesAsync();
    }
}
