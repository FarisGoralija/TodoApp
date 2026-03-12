using TodoApp.Api.Dtos.TodoDtos;

namespace TodoApp.Api.Services;

public interface ITodoItemService
{
    Task<TodoDto> CreateTodoAsync(int listId, TodoCreateDto dto, CancellationToken cancellationToken = default);
    Task<TodoDto> UpdateTodoAsync(int listId, int todoId, TodoUpdateDto dto, CancellationToken cancellationToken = default);
    Task DeleteTodoAsync(int listId, int todoId, CancellationToken cancellationToken = default);
    Task<TodoDto> UpdateTodoIsCompletedAsync(int listId, int todoId, bool isCompleted, CancellationToken cancellationToken = default);
}
