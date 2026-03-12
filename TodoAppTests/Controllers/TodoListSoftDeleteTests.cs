using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using TodoApp.Api.Data;
using TodoApp.Api.Dtos.TodoListDtos;
using TodoApp.Api.Models;

namespace TodoAppTests.Controllers;

public class TodoListSoftDeleteTests(TodoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task Delete_SoftDeletesList()
    {
        // Arrange
        var listId = await SeedTodoListAsync();

        // Act
        var deleteResponse = await Client.DeleteAsync($"/api/lists/{listId}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        
        // List should not be found in normal queries
        var getResponse = await Client.GetAsync($"/api/lists/{listId}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task Delete_SoftDeletesAllTodosInList()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        await SeedTodoAsync(listId);
        await SeedTodoAsync(listId);

        // Act
        await Client.DeleteAsync($"/api/lists/{listId}");

        // Assert
        var listResponse = await Client.GetAsync($"/api/lists/{listId}");
        Assert.Equal(HttpStatusCode.NotFound, listResponse.StatusCode);
    }

    [Fact]
    public async Task Restore_RestoresSoftDeletedList()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        await Client.DeleteAsync($"/api/lists/{listId}");

        // Act
        var restoreResponse = await Client.PostAsync($"/api/lists/{listId}/restore", null);

        // Assert
        Assert.Equal(HttpStatusCode.OK, restoreResponse.StatusCode);
        var restored = await restoreResponse.Content.ReadFromJsonAsync<TodoListDto>();
        Assert.NotNull(restored);
        Assert.Equal(listId, restored!.Id);

        // List should be found again
        var getResponse = await Client.GetAsync($"/api/lists/{listId}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
    }

    [Fact]
    public async Task Restore_RestoresAllTodosInList()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var todoId1 = await SeedTodoAsync(listId);
        var todoId2 = await SeedTodoAsync(listId);
        await Client.DeleteAsync($"/api/lists/{listId}");

        // Act
        await Client.PostAsync($"/api/lists/{listId}/restore", null);

        // Assert
        var listResponse = await Client.GetAsync($"/api/lists/{listId}");
        var list = await listResponse.Content.ReadFromJsonAsync<TodoListWithTodosDto>();
        Assert.NotNull(list);
        Assert.Equal(2, list!.Todos.Count);
    }

    [Fact]
    public async Task Restore_ReturnsConflict_WhenListNotDeleted()
    {
        // Arrange
        var listId = await SeedTodoListAsync();

        // Act
        var response = await Client.PostAsync($"/api/lists/{listId}/restore", null);

        // Assert
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // ==================== HELPER METHODS ====================

    private async Task<int> SeedTodoListAsync(string title = "Seeded List")
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TodoAppDbContext>();
        var list = new TodoList
        {
            Title = title,
            Description = "For testing",
            UserId = TestUser.UserId,
            CreatedAt = DateTime.UtcNow
        };
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        return list.Id;
    }

    private async Task<int> SeedTodoAsync(int listId, bool isCompleted = false)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TodoAppDbContext>();
        var todo = new Todo
        {
            Title = "Seeded Todo",
            Description = "For testing",
            TodoListId = listId,
            UserId = TestUser.UserId,
            Priority = TodoPriority.Medium,
            CreatedAt = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(1),
            IsCompleted = isCompleted,
            CompletedAt = isCompleted ? DateTime.UtcNow : null
        };
        db.Todos.Add(todo);
        await db.SaveChangesAsync();
        return todo.Id;
    }
}
