using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using TodoApp.Api.Data;
using TodoApp.Api.Dtos.TodoDtos;
using TodoApp.Api.Dtos.TodoListDtos;
using TodoApp.Api.Models;

namespace TodoAppTests.Controllers;

public class TodoSharedUserTests(TodoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private const string SharedUserId = "shared-user-id";
    private const string SharedUserEmail = "shared@todoapp.local";

    [Fact]
    public async Task SharedUser_CanCreateTodosInSharedList()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        await SeedUserAsync(SharedUserId, SharedUserEmail);
        await ShareListWithUserAsync(listId, SharedUserEmail, AccessLevel.Write);

        // Act
        var createTodoRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/lists/{listId}/todos")
        {
            Content = JsonContent.Create(new TodoCreateDto
            {
                Title = "Shared user todo",
                Description = "Created by shared user",
                Priority = TodoPriority.Medium,
                DueDate = DateTime.UtcNow.AddDays(1)
            })
        };
        createTodoRequest.Headers.Add("X-Test-UserId", SharedUserId);
        createTodoRequest.Headers.Add("X-Test-Email", SharedUserEmail);
        var createTodoResponse = await Client.SendAsync(createTodoRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Created, createTodoResponse.StatusCode);
        var createdTodo = await createTodoResponse.Content.ReadFromJsonAsync<TodoDto>();
        Assert.NotNull(createdTodo);
    }

    [Fact]
    public async Task SharedUser_CannotDeleteTodosInSharedList()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var todoId = await SeedTodoAsync(listId);
        await SeedUserAsync(SharedUserId, SharedUserEmail);
        await ShareListWithUserAsync(listId, SharedUserEmail, AccessLevel.Write);

        // Act
        var deleteTodoRequest = new HttpRequestMessage(HttpMethod.Delete, $"/api/lists/{listId}/todos/{todoId}");
        deleteTodoRequest.Headers.Add("X-Test-UserId", SharedUserId);
        deleteTodoRequest.Headers.Add("X-Test-Email", SharedUserEmail);
        var deleteTodoResponse = await Client.SendAsync(deleteTodoRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, deleteTodoResponse.StatusCode);
    }

    [Fact]
    public async Task SharedUser_CannotCreateTodosWithReadOnlyAccess()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        await SeedUserAsync(SharedUserId, SharedUserEmail);
        await ShareListWithUserAsync(listId, SharedUserEmail, AccessLevel.Read);

        var dto = new TodoCreateDto
        {
            Title = "Test Todo",
            Description = "Test Desc",
            Priority = TodoPriority.High,
            DueDate = DateTime.UtcNow.AddDays(1)
        };

        // Act
        var createTodoRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/lists/{listId}/todos")
        {
            Content = JsonContent.Create(dto)
        };
        createTodoRequest.Headers.Add("X-Test-UserId", SharedUserId);
        createTodoRequest.Headers.Add("X-Test-Email", SharedUserEmail);
        var response = await Client.SendAsync(createTodoRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task SharedUser_CannotUpdateTodosWithReadOnlyAccess()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var todoId = await SeedTodoAsync(listId);
        await SeedUserAsync(SharedUserId, SharedUserEmail);
        await ShareListWithUserAsync(listId, SharedUserEmail, AccessLevel.Read);

        var updateDto = new TodoUpdateDto
        {
            Title = "Updated Todo",
            Description = "Updated Desc",
            Priority = TodoPriority.Medium,
            DueDate = DateTime.UtcNow.AddDays(1)
        };

        // Act
        var updateTodoRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/lists/{listId}/todos/{todoId}")
        {
            Content = JsonContent.Create(updateDto)
        };
        updateTodoRequest.Headers.Add("X-Test-UserId", SharedUserId);
        updateTodoRequest.Headers.Add("X-Test-Email", SharedUserEmail);
        var response = await Client.SendAsync(updateTodoRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task SharedUser_CannotUpdateTodoCompletedWithReadOnlyAccess()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var todoId = await SeedTodoAsync(listId);
        await SeedUserAsync(SharedUserId, SharedUserEmail);
        await ShareListWithUserAsync(listId, SharedUserEmail, AccessLevel.Read);

        // Act
        var updateTodoRequest = new HttpRequestMessage(HttpMethod.Patch, $"/api/lists/{listId}/todos/{todoId}/complete")
        {
            Content = JsonContent.Create(true)
        };
        updateTodoRequest.Headers.Add("X-Test-UserId", SharedUserId);
        updateTodoRequest.Headers.Add("X-Test-Email", SharedUserEmail);
        var response = await Client.SendAsync(updateTodoRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task SharedUser_CanUpdateTodosWithWriteAccess()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var todoId = await SeedTodoAsync(listId);
        await SeedUserAsync(SharedUserId, SharedUserEmail);
        await ShareListWithUserAsync(listId, SharedUserEmail, AccessLevel.Write);

        var updateDto = new TodoUpdateDto
        {
            Title = "Updated Todo",
            Description = "Updated Desc",
            Priority = TodoPriority.Medium,
            DueDate = DateTime.UtcNow.AddDays(1)
        };

        // Act
        var updateTodoRequest = new HttpRequestMessage(HttpMethod.Put, $"/api/lists/{listId}/todos/{todoId}")
        {
            Content = JsonContent.Create(updateDto)
        };
        updateTodoRequest.Headers.Add("X-Test-UserId", SharedUserId);
        updateTodoRequest.Headers.Add("X-Test-Email", SharedUserEmail);
        var response = await Client.SendAsync(updateTodoRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<TodoDto>();
        Assert.NotNull(updated);
        Assert.Equal("Updated Todo", updated!.Title);
    }

    [Fact]
    public async Task SharedUser_CanUpdateTodoCompletedWithWriteAccess()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var todoId = await SeedTodoAsync(listId);
        await SeedUserAsync(SharedUserId, SharedUserEmail);
        await ShareListWithUserAsync(listId, SharedUserEmail, AccessLevel.Write);

        // Act
        var updateTodoRequest = new HttpRequestMessage(HttpMethod.Patch, $"/api/lists/{listId}/todos/{todoId}/complete")
        {
            Content = JsonContent.Create(true)
        };
        updateTodoRequest.Headers.Add("X-Test-UserId", SharedUserId);
        updateTodoRequest.Headers.Add("X-Test-Email", SharedUserEmail);
        var response = await Client.SendAsync(updateTodoRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var todo = await response.Content.ReadFromJsonAsync<TodoDto>();
        Assert.NotNull(todo);
        Assert.True(todo!.IsCompleted);
        Assert.NotNull(todo.CompletedAt);
    }

    // ==================== HELPER METHODS ====================

    private async Task ShareListWithUserAsync(int listId, string userEmail, AccessLevel accessLevel)
    {
        var shareResponse = await Client.PostAsJsonAsync(
            $"/api/lists/{listId}/permissions",
            new ShareTodoListDto
            {
                Email = userEmail,
                AccessLevel = accessLevel
            });
        Assert.Equal(HttpStatusCode.OK, shareResponse.StatusCode);
    }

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

    private async Task<ApplicationUser> SeedUserAsync(string userId, string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TodoAppDbContext>();
        return await DbSeeder.SeedUserAsync(db, userId, email);
    }
}
