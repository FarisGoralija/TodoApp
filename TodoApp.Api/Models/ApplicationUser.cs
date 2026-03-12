using Microsoft.AspNetCore.Identity;

namespace TodoApp.Api.Models;

public class ApplicationUser : IdentityUser
{
    public string? FullName { get; set; }
    public ICollection<TodoList> TodoLists { get; set; } = [];
    public ICollection<TodoListPermission> SharedTodoListPermissions { get; set; } = [];
    public ICollection<TodoListFavorite> FavoriteTodoLists { get; set; } = [];
}