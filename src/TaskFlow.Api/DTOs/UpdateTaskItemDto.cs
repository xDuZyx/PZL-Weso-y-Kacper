
namespace TaskFlow.Api.DTOs;

public class UpdateTaskItemDto
{
    public required string Title { get; set; }
    public string? Description { get; set; }
    public TaskFlow.Api.Models.TaskItemStatus Status { get; set; }
}
