using TodoApp.Api.Dtos.TodoDtos;
using TodoApp.Api.Models;

namespace TodoApp.Api.Services.Mappings;

public static class TodoMappings
{
    public static TodoDto ToDto(this Todo todo)
    {
        return new TodoDto
        {
            Id = todo.Id,
            Title = todo.Title,
            Description = todo.Description,
            IsCompleted = todo.IsCompleted,
            CompletedAt = todo.CompletedAt,
            CreatedAt = todo.CreatedAt,
            DueDate = todo.DueDate,
            Priority = todo.Priority,
            TodoListId = todo.TodoListId
        };
    }
}
