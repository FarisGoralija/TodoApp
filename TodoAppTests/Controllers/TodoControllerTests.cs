using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using TodoApp.Api.Data;
using TodoApp.Api.Dtos.TodoDtos;
using TodoApp.Api.Dtos.TodoListDtos;
using TodoApp.Api.Models;

namespace TodoAppTests.Controllers;

public class TodoControllerTests(TodoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    // ==================== TODO CRUD TESTS ====================

    [Fact]
    public async Task CreateTodo_CreatesTodoInList()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var dto = new TodoCreateDto
        {
            Title = "Test Todo",
            Description = "Test Desc",
            Priority = TodoPriority.High,
            DueDate = DateTime.UtcNow.AddDays(1)
        };

        // Act
        var response = await Client.PostAsJsonAsync($"/api/lists/{listId}/todos", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var todo = await response.Content.ReadFromJsonAsync<TodoDto>();
        Assert.NotNull(todo);
        Assert.Equal("Test Todo", todo!.Title);
        Assert.False(todo.IsCompleted);
        Assert.Equal(listId, todo.TodoListId);
    }

    [Fact]
    public async Task CreateTodo_ValidatesData_Trimming()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var dto = new TodoCreateDto
        {
            Title = "  Test Todo  ",
            Description = "  Test Description  ",
            Priority = TodoPriority.Medium,
            DueDate = DateTime.UtcNow.AddDays(1)
        };

        // Act
        var response = await Client.PostAsJsonAsync($"/api/lists/{listId}/todos", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var todo = await response.Content.ReadFromJsonAsync<TodoDto>();
        Assert.NotNull(todo);
        Assert.Equal("Test Todo", todo!.Title);
        Assert.Equal("Test Description", todo.Description);
    }

    [Fact]
    public async Task CreateTodo_ReturnsNotFound_WhenListDoesNotExist()
    {
        // Arrange
        var dto = new TodoCreateDto
        {
            Title = "Test Todo",
            Description = "Test Desc",
            Priority = TodoPriority.High,
            DueDate = DateTime.UtcNow.AddDays(1)
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/lists/99999/todos", dto);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTodo_UpdatesTodo()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var todoId = await SeedTodoAsync(listId);
        var updateDto = new TodoUpdateDto
        {
            Title = "Updated Todo",
            Description = "Updated Desc",
            Priority = TodoPriority.Low,
            DueDate = DateTime.UtcNow.AddDays(2)
        };

        // Act
        var response = await Client.PutAsJsonAsync($"/api/lists/{listId}/todos/{todoId}", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<TodoDto>();
        Assert.NotNull(updated);
        Assert.Equal("Updated Todo", updated!.Title);
        Assert.Equal(TodoPriority.Low, updated.Priority);
    }

    [Fact]
    public async Task UpdateTodo_ReturnsNotFound_WhenListDoesNotExist()
    {
        // Arrange
        var updateDto = new TodoUpdateDto
        {
            Title = "Updated Todo",
            Description = "Updated Desc",
            Priority = TodoPriority.Medium,
            DueDate = DateTime.UtcNow.AddDays(1)
        };

        // Act
        var response = await Client.PutAsJsonAsync("/api/lists/99999/todos/99999", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTodo_ReturnsNotFound_WhenTodoDoesNotExist()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var updateDto = new TodoUpdateDto
        {
            Title = "Updated Todo",
            Description = "Updated Desc",
            Priority = TodoPriority.Medium,
            DueDate = DateTime.UtcNow.AddDays(1)
        };

        // Act
        var response = await Client.PutAsJsonAsync($"/api/lists/{listId}/todos/99999", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteTodo_SoftDeletesTodo()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var todoId = await SeedTodoAsync(listId);

        // Act
        var deleteResponse = await Client.DeleteAsync($"/api/lists/{listId}/todos/{todoId}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        
        // Todo should not appear in list
        var listResponse = await Client.GetAsync($"/api/lists/{listId}");
        var list = await listResponse.Content.ReadFromJsonAsync<TodoListWithTodosDto>();
        Assert.Empty(list!.Todos);
    }

    [Fact]
    public async Task DeleteTodo_ThrowsNotFound_WhenTodoDoesNotExist()
    {
        // Arrange
        var listId = await SeedTodoListAsync();

        // Act
        var response = await Client.DeleteAsync($"/api/lists/{listId}/todos/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DeleteTodo_ThrowsNotFound_WhenListDoesNotExist()
    {
        // Act
        var response = await Client.DeleteAsync("/api/lists/99999/todos/1");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTodoIsCompleted_MarksTodoCompleted()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var todoId = await SeedTodoAsync(listId);

        // Act
        var response = await Client.PatchAsJsonAsync($"/api/lists/{listId}/todos/{todoId}/complete", true);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var todo = await response.Content.ReadFromJsonAsync<TodoDto>();
        Assert.NotNull(todo);
        Assert.True(todo!.IsCompleted);
        Assert.NotNull(todo.CompletedAt);
    }

    [Fact]
    public async Task UpdateTodoIsCompleted_MarksTodoIncomplete()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var todoId = await SeedTodoAsync(listId, isCompleted: true);

        // Act
        var response = await Client.PatchAsJsonAsync($"/api/lists/{listId}/todos/{todoId}/complete", false);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var todo = await response.Content.ReadFromJsonAsync<TodoDto>();
        Assert.NotNull(todo);
        Assert.False(todo!.IsCompleted);
        Assert.Null(todo.CompletedAt);
    }

    [Fact]
    public async Task UpdateTodoIsCompleted_ThrowsNotFound_WhenTodoDoesNotExist()
    {
        // Arrange
        var listId = await SeedTodoListAsync();

        // Act
        var response = await Client.PatchAsJsonAsync($"/api/lists/{listId}/todos/99999/complete", true);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateTodoIsCompleted_ThrowsNotFound_WhenListDoesNotExist()
    {
        // Act
        var response = await Client.PatchAsJsonAsync("/api/lists/99999/todos/1/complete", true);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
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
