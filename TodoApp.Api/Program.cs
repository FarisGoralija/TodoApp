using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using TodoApp.Api.Data;
using TodoApp.Api.Models;
using TodoApp.Api.Services;
using TodoApp.Api.Services.Auth;

public class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        const string ReactFrontendCorsPolicy = "ReactFrontend";
        
        // ----------------------------
        // Services
        // ----------------------------
        builder.Services.AddControllers();
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen();
        builder.Services.AddCors(options =>
        {
            options.AddPolicy(ReactFrontendCorsPolicy, policy =>
            {
                policy
                    .WithOrigins("http://localhost:3000", "http://127.0.0.1:3000")
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });

        // Skip SQL Server during tests
        if (!builder.Environment.IsEnvironment("Testing"))
        {
            builder.Services.AddDbContext<TodoAppDbContext>(options =>
                options.UseSqlServer(
                    builder.Configuration.GetConnectionString("DefaultConnection")));
        }
        builder.Services.AddIdentityApiEndpoints<ApplicationUser>()
            .AddEntityFrameworkStores<TodoAppDbContext>();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<ICurrentUser, CurrentUser>();
        builder.Services.AddScoped<ITodoListService, TodoListService>();
        builder.Services.AddScoped<ITodoItemService, TodoItemService>();
        builder.Services.AddScoped<IAuthorizationService, AuthorizationService>();

        var app = builder.Build();
        
        // ----------------------------
        // Middleware
        // ----------------------------
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
        
        // Global exception mapping
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                context.Response.ContentType = "application/json";
                var exception = context.Features
                    .Get<IExceptionHandlerFeature>()?.Error;
                context.Response.StatusCode = exception switch
                {
                    KeyNotFoundException => StatusCodes.Status404NotFound,
                    UnauthorizedAccessException => StatusCodes.Status403Forbidden,
                    InvalidOperationException => StatusCodes.Status409Conflict,
                    _ => StatusCodes.Status500InternalServerError
                };
                await context.Response.WriteAsJsonAsync(new
                {
                    error = exception?.Message
                });
            });
        });
        app.UseHttpsRedirection();
        app.UseCors(ReactFrontendCorsPolicy);
        app.UseAuthentication();
        app.UseAuthorization();
        
        // ----------------------------
        // Endpoints
        // ----------------------------
        app.MapIdentityApi<ApplicationUser>();
        app.MapControllers();
        app.Run();
    }
}
