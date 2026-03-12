using Microsoft.EntityFrameworkCore;
using TodoApp.Api.Constants;
using TodoApp.Api.Data;
using TodoApp.Api.Dtos.TodoDtos;
using TodoApp.Api.Models;
using TodoApp.Api.Services.Auth;
using TodoApp.Api.Services.Mappings;

namespace TodoApp.Api.Services;

public class TodoItemService(TodoAppDbContext db, ICurrentUser currentUser, IAuthorizationService authService) : ITodoItemService
{
    public async Task<TodoDto> CreateTodoAsync(int listId, TodoCreateDto dto, CancellationToken cancellationToken = default)
    {
        var list = await db.TodoLists
            .FirstOrDefaultAsync(l => l.Id == listId, cancellationToken)
            ?? throw new KeyNotFoundException(ErrorMessages.TodoListNotFound);

        if (!await authService.HasWriteAccessAsync(listId, currentUser.UserId!, cancellationToken))
            throw new UnauthorizedAccessException(ErrorMessages.NoWriteAccessToList);

        var todo = new Todo
        {
            Title = dto.Title,
            Description = dto.Description,
            DueDate = dto.DueDate,
            Priority = dto.Priority,
            UserId = currentUser.UserId!,
            TodoListId = listId,
            CreatedAt = DateTime.UtcNow,
            IsCompleted = false,
            CompletedAt = null
        };

        db.Todos.Add(todo);
        await db.SaveChangesAsync(cancellationToken);
        return todo.ToDto();
    }

    public async Task<TodoDto> UpdateTodoAsync(int listId, int todoId, TodoUpdateDto dto, CancellationToken cancellationToken = default)
    {
        var list = await db.TodoLists
            .FirstOrDefaultAsync(l => l.Id == listId, cancellationToken)
            ?? throw new KeyNotFoundException(ErrorMessages.TodoListNotFound);

        if (!await authService.HasWriteAccessAsync(listId, currentUser.UserId!, cancellationToken))
            throw new UnauthorizedAccessException(ErrorMessages.NoWriteAccessToList);

        var todo = await db.Todos
            .FirstOrDefaultAsync(t => t.Id == todoId && t.TodoListId == listId, cancellationToken)
            ?? throw new KeyNotFoundException(ErrorMessages.TodoNotFound);

        todo.Title = dto.Title;
        todo.Description = dto.Description;
        todo.DueDate = dto.DueDate;
        todo.Priority = dto.Priority;

        await db.SaveChangesAsync(cancellationToken);
        return todo.ToDto();
    }

    public async Task DeleteTodoAsync(int listId, int todoId, CancellationToken cancellationToken = default)
    {
        var list = await db.TodoLists
            .FirstOrDefaultAsync(l => l.Id == listId, cancellationToken)
            ?? throw new KeyNotFoundException(ErrorMessages.TodoListNotFound);

        if (!await authService.HasWriteAccessAsync(listId, currentUser.UserId!, cancellationToken))
            throw new UnauthorizedAccessException(ErrorMessages.NoWriteAccessToList);

        var todo = await db.Todos
            .FirstOrDefaultAsync(t => t.Id == todoId && t.TodoListId == listId, cancellationToken)
            ?? throw new KeyNotFoundException(ErrorMessages.TodoNotFound);

        // Only list owners can delete todos
        if (list.UserId != currentUser.UserId)
            throw new UnauthorizedAccessException(ErrorMessages.OnlyOwnerCanDeleteTodos);

        // Soft delete using domain behavior
        todo.SoftDelete(currentUser.UserId);

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<TodoDto> UpdateTodoIsCompletedAsync(int listId, int todoId, bool isCompleted, CancellationToken cancellationToken = default)
    {
        var list = await db.TodoLists
            .FirstOrDefaultAsync(l => l.Id == listId, cancellationToken)
            ?? throw new KeyNotFoundException(ErrorMessages.TodoListNotFound);

        if (!await authService.HasWriteAccessAsync(listId, currentUser.UserId!, cancellationToken))
            throw new UnauthorizedAccessException(ErrorMessages.NoWriteAccessToTodo);

        var todo = await db.Todos
            .FirstOrDefaultAsync(t => t.Id == todoId && t.TodoListId == listId, cancellationToken)
            ?? throw new KeyNotFoundException(ErrorMessages.TodoNotFound);

        // Mark as completed using domain behavior
        todo.MarkCompleted(isCompleted);

        await db.SaveChangesAsync(cancellationToken);
        return todo.ToDto();
    }
}
