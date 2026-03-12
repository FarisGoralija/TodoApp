using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using TodoApp.Api.Data;
using TodoApp.Api.Dtos.TodoListDtos;
using TodoApp.Api.Models;

namespace TodoAppTests.Controllers;

public class TodoListAuthorizationTests(TodoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    private const string SharedUserId = "shared-user-id";
    private const string SharedUserEmail = "shared@todoapp.local";

    [Fact]
    public async Task GetById_ReturnsForbidden_WhenUserDoesNotHaveReadAccess()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        await SeedUserAsync(SharedUserId, SharedUserEmail);
        // Don't share the list

        // Act
        var getRequest = new HttpRequestMessage(HttpMethod.Get, $"/api/lists/{listId}");
        getRequest.Headers.Add("X-Test-UserId", SharedUserId);
        getRequest.Headers.Add("X-Test-Email", SharedUserEmail);
        var response = await Client.SendAsync(getRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Update_ReturnsForbidden_WhenUserIsNotOwner()
    {
        // Arrange
        var listId = await SeedListForOtherOwnerAsync();
        var updateDto = new TodoListDto
        {
            Id = listId,
            Title = "Updated Title",
            Description = "Updated Description"
        };

        // Act
        var response = await Client.PutAsJsonAsync($"/api/lists/{listId}", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ReturnsForbidden_WhenUserIsNotOwner()
    {
        // Arrange
        var listId = await SeedListForOtherOwnerAsync();

        // Act
        var response = await Client.DeleteAsync($"/api/lists/{listId}");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Delete_ThrowsNotFound_WhenListDoesNotExist()
    {
        // Act
        var response = await Client.DeleteAsync("/api/lists/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Restore_ReturnsForbidden_WhenUserIsNotOwner()
    {
        // Arrange
        var listId = await SeedListForOtherOwnerAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TodoAppDbContext>();
        var list = await db.TodoLists.FindAsync(listId);
        list.SoftDelete("someone-else");
        await db.SaveChangesAsync();

        // Act
        var response = await Client.PostAsync($"/api/lists/{listId}/restore", null);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Restore_ReturnsNotFound_WhenListDoesNotExist()
    {
        // Act
        var response = await Client.PostAsync("/api/lists/99999/restore", null);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ==================== PERMISSION TESTS ====================

    [Fact]
    public async Task Share_ReturnsOk_WhenUserExists()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        await SeedUserAsync(SharedUserId, SharedUserEmail);

        // Act
        var response = await Client.PostAsJsonAsync(
            $"/api/lists/{listId}/permissions",
            new ShareTodoListDto
            {
                Email = SharedUserEmail,
                AccessLevel = AccessLevel.Read
            });

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Share_ReturnsNotFound_WhenTargetUserMissing()
    {
        // Arrange
        var listId = await SeedTodoListAsync();

        // Act
        var response = await Client.PostAsJsonAsync(
            $"/api/lists/{listId}/permissions",
            new ShareTodoListDto
            {
                Email = "missing@todoapp.local",
                AccessLevel = AccessLevel.Read
            });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Share_ReturnsForbidden_WhenUserIsNotOwner()
    {
        // Arrange
        var listId = await SeedListForOtherOwnerAsync();

        // Act
        var response = await Client.PostAsJsonAsync(
            $"/api/lists/{listId}/permissions",
            new ShareTodoListDto
            {
                Email = SharedUserEmail,
                AccessLevel = AccessLevel.Read
            });

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ManagePermissions_ReturnsNotFound_WhenListDoesNotExist()
    {
        // Act
        var response = await Client.PostAsJsonAsync(
            "/api/lists/99999/permissions",
            new ShareTodoListDto
            {
                Email = SharedUserEmail,
                AccessLevel = AccessLevel.Read
            });

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ManagePermissions_ReturnsBadRequest_WhenAccessLevelIsInvalid()
    {
        // Arrange
        var listId = await SeedTodoListAsync();

        // Act
        var response = await Client.PostAsJsonAsync(
            $"/api/lists/{listId}/permissions",
            new ShareTodoListDto
            {
                Email = SharedUserEmail,
                AccessLevel = (AccessLevel)999
            });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ==================== SHARED USER TESTS ====================

    [Fact]
    public async Task SharedUser_CanReadSharedList()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        await SeedUserAsync(SharedUserId, SharedUserEmail);
        await ShareListWithUserAsync(listId, SharedUserEmail, AccessLevel.Read);

        // Act
        var listsRequest = new HttpRequestMessage(HttpMethod.Get, "/api/lists");
        listsRequest.Headers.Add("X-Test-UserId", SharedUserId);
        listsRequest.Headers.Add("X-Test-Email", SharedUserEmail);
        var listsResponse = await Client.SendAsync(listsRequest);

        // Assert
        Assert.Equal(HttpStatusCode.OK, listsResponse.StatusCode);
        var lists = await listsResponse.Content.ReadFromJsonAsync<List<TodoListDto>>();
        Assert.NotNull(lists);
        Assert.Contains(lists, l => l.Id == listId);
    }

    [Fact]
    public async Task SharedUser_CannotDeleteSharedList()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        await SeedUserAsync(SharedUserId, SharedUserEmail);
        await ShareListWithUserAsync(listId, SharedUserEmail, AccessLevel.Write);

        // Act
        var deleteListRequest = new HttpRequestMessage(HttpMethod.Delete, $"/api/lists/{listId}");
        deleteListRequest.Headers.Add("X-Test-UserId", SharedUserId);
        deleteListRequest.Headers.Add("X-Test-Email", SharedUserEmail);
        var deleteListResponse = await Client.SendAsync(deleteListRequest);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, deleteListResponse.StatusCode);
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

    private async Task<int> SeedListForOtherOwnerAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TodoAppDbContext>();
        var list = new TodoList
        {
            Title = "Other Owner List",
            Description = "Owned by someone else",
            UserId = "someone-else",
            CreatedAt = DateTime.UtcNow
        };
        db.TodoLists.Add(list);
        await db.SaveChangesAsync();
        return list.Id;
    }

    private async Task<ApplicationUser> SeedUserAsync(string userId, string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TodoAppDbContext>();
        return await DbSeeder.SeedUserAsync(db, userId, email);
    }
}
