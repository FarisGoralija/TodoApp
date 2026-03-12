using TodoApp.Api.Dtos.TodoListDtos;
using TodoApp.Api.Models;

namespace TodoApp.Api.Services;

public interface ITodoListService
{
    Task<List<TodoListDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<TodoListDto> CreateAsync(string title, string? description, CancellationToken cancellationToken = default);
    Task<TodoListWithTodosDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<TodoListDto> UpdateAsync(int id, string title, string? description, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    Task ManagePermissions(int id, string email, AccessLevel accessLevel = AccessLevel.None, CancellationToken cancellationToken = default);
    Task<TodoListDto> RestoreAsync(int id, CancellationToken cancellationToken = default);
    Task<TodoListDto> SetFavoriteAsync(int id, bool isFavorite, CancellationToken cancellationToken = default);
}
