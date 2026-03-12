using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using TodoApp.Api.Data;
using TodoApp.Api.Dtos.TodoDtos;
using TodoApp.Api.Dtos.TodoListDtos;
using TodoApp.Api.Models;

namespace TodoAppTests.Controllers;

public class TodoListControllerTests(TodoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    // ==================== LIST CRUD TESTS ====================

    [Fact]
    public async Task GetAll_ReturnsEmpty_WhenNoLists()
    {
        // Act
        var response = await Client.GetAsync("/api/lists");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var lists = await response.Content.ReadFromJsonAsync<List<TodoListDto>>();
        Assert.NotNull(lists);
        Assert.Empty(lists!);
    }

    [Fact]
    public async Task GetAll_ReturnsUserListsOnly()
    {
        // Arrange
        await SeedTodoListAsync();
        await SeedTodoListAsync("Second List");
        await SeedListForOtherOwnerAsync();

        // Act
        var response = await Client.GetAsync("/api/lists");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var lists = await response.Content.ReadFromJsonAsync<List<TodoListDto>>();
        Assert.NotNull(lists);
        Assert.Equal(2, lists!.Count);
    }

    [Fact]
    public async Task Create_ReturnsCreatedList()
    {
        // Arrange
        var dto = new CreateTodoListDto
        {
            Title = "My List",
            Description = "My Description"
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/lists", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<TodoListDto>();
        Assert.NotNull(list);
        Assert.Equal("My List", list!.Title);
        Assert.Equal("My Description", list.Description);
    }

    [Fact]
    public async Task Create_TrimsTitleAndDescription()
    {
        // Arrange
        var dto = new CreateTodoListDto
        {
            Title = "  My List  ",
            Description = "  My Description  "
        };

        // Act
        var response = await Client.PostAsJsonAsync("/api/lists", dto);

        // Assert
        var list = await response.Content.ReadFromJsonAsync<TodoListDto>();
        Assert.NotNull(list);
        Assert.Equal("My List", list!.Title);
        Assert.Equal("My Description", list.Description);
    }

    [Fact]
    public async Task GetById_ReturnsListWithTodos()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        await SeedTodoAsync(listId);

        // Act
        var response = await Client.GetAsync($"/api/lists/{listId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var list = await response.Content.ReadFromJsonAsync<TodoListWithTodosDto>();
        Assert.NotNull(list);
        Assert.Equal(listId, list!.Id);
        Assert.Single(list.Todos);
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_WhenListDoesNotExist()
    {
        // Act
        var response = await Client.GetAsync("/api/lists/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_UpdatesList()
    {
        // Arrange
        var listId = await SeedTodoListAsync();
        var updateDto = new TodoListDto
        {
            Id = listId,
            Title = "Updated Title",
            Description = "Updated Description"
        };

        // Act
        var response = await Client.PutAsJsonAsync($"/api/lists/{listId}", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<TodoListDto>();
        Assert.NotNull(updated);
        Assert.Equal("Updated Title", updated!.Title);
        Assert.Equal("Updated Description", updated.Description);
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenListDoesNotExist()
    {
        // Arrange
        var updateDto = new TodoListDto
        {
            Id = 99999,
            Title = "Updated Title",
            Description = "Updated Description"
        };

        // Act
        var response = await Client.PutAsJsonAsync("/api/lists/99999", updateDto);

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
