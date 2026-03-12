using Microsoft.EntityFrameworkCore;
using TodoApp.Api.Data;
using TodoApp.Api.Models;

namespace TodoApp.Api.Services.Auth;

public interface IAuthorizationService
{
    Task<bool> HasReadAccessAsync(int todoListId, string userId, CancellationToken cancellationToken = default);
    Task<bool> HasWriteAccessAsync(int todoListId, string userId, CancellationToken cancellationToken = default);
}

public class AuthorizationService(TodoAppDbContext db) : IAuthorizationService
{
    public async Task<bool> HasReadAccessAsync(int todoListId, string userId, CancellationToken cancellationToken = default)
    {
        // Check if user is the owner
        var isOwner = await db.TodoLists
            .AsNoTracking()
            .AnyAsync(l => l.Id == todoListId && l.UserId == userId, cancellationToken);
        
        if (isOwner)
            return true;

        // Check permissions
        return await db.TodoListPermissions
            .AsNoTracking()
            .AnyAsync(p => p.TodoListId == todoListId && 
                         p.UserId == userId && 
                         p.AccessLevel >= AccessLevel.Read, cancellationToken);
    }

    public async Task<bool> HasWriteAccessAsync(int todoListId, string userId, CancellationToken cancellationToken = default)
    {
        // Check if user is the owner
        var isOwner = await db.TodoLists
            .AsNoTracking()
            .AnyAsync(l => l.Id == todoListId && l.UserId == userId, cancellationToken);
        
        if (isOwner)
            return true;

        // Check permissions
        return await db.TodoListPermissions
            .AsNoTracking()
            .AnyAsync(p => p.TodoListId == todoListId && 
                         p.UserId == userId && 
                         p.AccessLevel >= AccessLevel.Write, cancellationToken);
    }
}
