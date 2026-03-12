using Microsoft.Extensions.DependencyInjection;
using TodoApp.Api.Data;

namespace TodoAppTests;

public abstract class IntegrationTestBase : IClassFixture<TodoWebApplicationFactory>
{
    protected readonly HttpClient Client;
    protected IntegrationTestBase(TodoWebApplicationFactory factory)
    {
        Client = factory.CreateClient();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TodoAppDbContext>();
        //  Reset DB per test
        db.Database.EnsureDeleted();
        db.Database.EnsureCreated();
    }
}