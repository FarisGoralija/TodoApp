using Microsoft.EntityFrameworkCore;
using TodoApp.Api.Data;
using TodoApp.Api.Models;
namespace TodoAppTests;

public static class DbSeeder
{
    public static async Task<int> SeedTodoListAsync(TodoAppDbContext db)
    {
        var list = new TodoList
        {
            Title = "Test List",
            Description = "A list for integration tests",
            UserId = TestUser.UserId,
            CreatedAt = DateTime.UtcNow
        };
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        return list.Id;
    }
    public static async Task<int> SeedTodoAsync(TodoAppDbContext db, int listId)
    {
        var todo = new Todo
        {
            Title = "Seeded Todo",
            Description = "For testing",
            Priority = TodoPriority.High,
            TodoListId = listId,
            UserId = TestUser.UserId,
            CreatedAt = DateTime.UtcNow,
            IsCompleted = false
        };
        db.Todos.Add(todo);
        await db.SaveChangesAsync();
        return todo.Id;
    }
    public static async Task<ApplicationUser> SeedUserAsync(
        TodoAppDbContext db,
        string userId,
        string email)
    {
        var existing = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (existing != null)
        {
            return existing;
        }
        var user = new ApplicationUser
        {
            Id = userId,
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            SecurityStamp = Guid.NewGuid().ToString()
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }
}