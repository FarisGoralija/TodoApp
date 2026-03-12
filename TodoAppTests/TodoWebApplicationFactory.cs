using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using TodoApp.Api.Data;

namespace TodoAppTests;

public class TodoWebApplicationFactory : WebApplicationFactory<Program>
{
    //  Shared root so all scopes see the same DB
    private static readonly InMemoryDatabaseRoot _databaseRoot = new();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            // Remove existing DbContext registrations
            var descriptors = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<TodoAppDbContext>) ||
                    d.ServiceType == typeof(TodoAppDbContext))
                .ToList();
            foreach (var descriptor in descriptors)
            {
                services.Remove(descriptor);
            }
            //  Shared InMemory database
            services.AddDbContext<TodoAppDbContext>(options =>
            {
                options.UseInMemoryDatabase(
                    "TodoApp_TestDb",
                    _databaseRoot);
            });
            // Replace authentication
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.Scheme;
                options.DefaultChallengeScheme = TestAuthHandler.Scheme;
            })
            .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.Scheme, _ => { });
        });
    }
}