using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TodoApp.Api.Data;
using TodoApp.Api.Dtos.TodoDtos;
using TodoApp.Api.Dtos.TodoListDtos;
using TodoApp.Api.Models;
using TodoApp.Api.Services.Auth;
using TodoApp.Api.Services.Mappings;
namespace TodoApp.Api.Services;

public class TodoListService(TodoAppDbContext db, ICurrentUser currentUser, UserManager<ApplicationUser> userManager, IAuthorizationService authService) : ITodoListService
{
    public async Task<TodoListDto> CreateAsync(string title, string? description, CancellationToken cancellationToken = default)
    {
        var list = new TodoList
        {
            Title = title.Trim(),
            Description = (description ?? string.Empty).Trim(),
            UserId = currentUser.UserId!,
        };

        db.TodoLists.Add(list);
        await db.SaveChangesAsync(cancellationToken);
        return list.ToDto(currentUser.Email, false);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var list = await db.TodoLists
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("List not found");

        // Check if user is the owner
        if (list.UserId != currentUser.UserId)
            throw new UnauthorizedAccessException("Only the list owner can delete lists.");

        // Using a transaction to ensure atomicity
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Soft delete the list using domain behavior
            list.SoftDelete(currentUser.UserId);

            // Bulk update all todos in the list for better performance
            await db.Todos
                .Where(t => t.TodoListId == id)
                .ExecuteUpdateAsync(t => t
                    .SetProperty(x => x.IsDeleted, true)
                    .SetProperty(x => x.DeletedAt, DateTime.UtcNow)
                    .SetProperty(x => x.DeletedBy, currentUser.UserId), cancellationToken);

            await db.SaveChangesAsync(cancellationToken);
            
            // Commit the transaction if everything succeeded
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            // Rollback if anything failed
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<List<TodoListDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        return await db.TodoLists
            .Where(l =>
                l.UserId == userId ||
                l.Permissions.Any(p => p.UserId == userId))
            .Select(l => new TodoListDto
            {
                Id = l.Id,
                Title = l.Title,
                Description = l.Description,
                CreatedAt = l.CreatedAt,
                OwnerEmail = db.Users
                    .Where(u => u.Id == l.UserId)
                    .Select(u => u.Email)
                    .FirstOrDefault(),
                IsFavorite = db.TodoListFavorites
                    .Any(f => f.UserId == userId && f.TodoListId == l.Id)
            })
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<TodoListWithTodosDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var listEntity = await db.TodoLists
            .Include(l => l.Todos)
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);

        if (listEntity == null)
            throw new KeyNotFoundException("List not found");

        if (!await authService.HasReadAccessAsync(id, currentUser.UserId!, cancellationToken))
            throw new UnauthorizedAccessException("You cannot access this list.");

        var ownerEmail = await db.Users
            .Where(u => u.Id == listEntity.UserId)
            .Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken);

        var isFavorite = await db.TodoListFavorites
            .AnyAsync(f => f.UserId == currentUser.UserId && f.TodoListId == id, cancellationToken);

        return new TodoListWithTodosDto
        {
            Id = listEntity.Id,
            Title = listEntity.Title,
            Description = listEntity.Description ?? string.Empty,
            CreatedAt = listEntity.CreatedAt,
            OwnerEmail = ownerEmail,
            IsFavorite = isFavorite,
            Todos = listEntity.Todos
                .OrderBy(todo => todo.DueDate)
                .Select(todo => new TodoDto
                {
                    Id = todo.Id,
                    Title = todo.Title,
                    Description = todo.Description,
                    IsCompleted = todo.IsCompleted,
                    CompletedAt = todo.CompletedAt,
                    CreatedAt = todo.CreatedAt,
                    DueDate = todo.DueDate,
                    Priority = todo.Priority,
                    TodoListId = todo.TodoListId
                })
                .ToList()
        };
    }

    public async Task<TodoListDto> UpdateAsync(int id, string title, string? description, CancellationToken cancellationToken = default)
    {
        var list = await db.TodoLists.FirstOrDefaultAsync(list => list.Id == id, cancellationToken)
               ?? throw new KeyNotFoundException("List not found");

        if (list.UserId != currentUser.UserId)
            throw new UnauthorizedAccessException("You cannot access another user's list");

        list.Title = title.Trim();
        list.Description = (description ?? string.Empty).Trim();

        await db.SaveChangesAsync(cancellationToken);
        var isFavorite = await db.TodoListFavorites
            .AnyAsync(f => f.UserId == currentUser.UserId && f.TodoListId == list.Id, cancellationToken);
        return list.ToDto(currentUser.Email, isFavorite);
    }

    public async Task ManagePermissions(
   int listId,
   string email,
   AccessLevel accessLevel,
   CancellationToken cancellationToken)
    {
        var list = await db.TodoLists
            .FirstOrDefaultAsync(l => l.Id == listId, cancellationToken)
            ?? throw new KeyNotFoundException();

        if (list.UserId != currentUser.UserId)
            throw new UnauthorizedAccessException();

        var user = await userManager.FindByEmailAsync(email)
            ?? throw new KeyNotFoundException();

        if (accessLevel == AccessLevel.None)
        {
            await RemovePermissionAsync(listId, user.Id, cancellationToken);
        }
        else
        {

            await AddOrUpdatePermissionAsync(listId, user.Id, accessLevel, cancellationToken);
        }
    }

    private async Task AddOrUpdatePermissionAsync(
   int listId,
   string userId,
   AccessLevel accessLevel,
   CancellationToken cancellationToken = default)
    {
        if (accessLevel == AccessLevel.None)
            throw new ArgumentException("Use RemovePermissionAsync for AccessLevel.None.", nameof(accessLevel));
        // Check if a permission already exists for this user and list
        var existing = await db.TodoListPermissions
            .FirstOrDefaultAsync(p => p.TodoListId == listId && p.UserId == userId, cancellationToken);
        if (existing != null)
        {
            // Update the access level if it has changed
            if (existing.AccessLevel != accessLevel)
            {
                existing.AccessLevel = accessLevel;
                db.TodoListPermissions.Update(existing); // optional but explicit
                await db.SaveChangesAsync(cancellationToken);
            }
        }
        else
        {
            var permission = new TodoListPermission
            {
                TodoListId = listId,
                UserId = userId,
                AccessLevel = accessLevel
            };
            db.TodoListPermissions.Add(permission);
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task RemovePermissionAsync(
        int listId,
        string userId,
        CancellationToken cancellationToken = default)
    {
        var existing = await db.TodoListPermissions
            .FirstOrDefaultAsync(p => p.TodoListId == listId && p.UserId == userId, cancellationToken);

        if (existing == null)
            return;

        db.TodoListPermissions.Remove(existing);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<TodoListDto> RestoreAsync(int id, CancellationToken cancellationToken = default)
    {
        var list = await db.TodoLists
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("List not found");

        if (list.UserId != currentUser.UserId)
            throw new UnauthorizedAccessException("Only the list owner can restore lists.");

        // Using a transaction to ensure atomicity
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            // Restore the list using domain behavior
            list.Restore();

            // Bulk restore all soft-deleted todos in the list for better performance
            await db.Todos
                .Where(t => t.TodoListId == id && t.IsDeleted)
                .ExecuteUpdateAsync(t => t
                    .SetProperty(x => x.IsDeleted, false)
                    .SetProperty(x => x.DeletedAt, (DateTime?)null)
                    .SetProperty(x => x.DeletedBy, (string?)null), cancellationToken);

            await db.SaveChangesAsync(cancellationToken);
            
            // Commit the transaction if everything succeeded
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            // Rollback if anything failed
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }

        var isFavorite = await db.TodoListFavorites
            .AnyAsync(f => f.UserId == currentUser.UserId && f.TodoListId == list.Id, cancellationToken);
        return list.ToDto(currentUser.Email, isFavorite);
    }

    public async Task<TodoListDto> SetFavoriteAsync(int id, bool isFavorite, CancellationToken cancellationToken = default)
    {
        var list = await db.TodoLists
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken)
            ?? throw new KeyNotFoundException("List not found");

        if (!await authService.HasReadAccessAsync(id, currentUser.UserId!, cancellationToken))
            throw new UnauthorizedAccessException("You cannot access this list.");

        var existingFavorite = await db.TodoListFavorites
            .FirstOrDefaultAsync(f => f.UserId == currentUser.UserId && f.TodoListId == id, cancellationToken);

        if (isFavorite && existingFavorite is null)
        {
            db.TodoListFavorites.Add(new TodoListFavorite
            {
                TodoListId = id,
                UserId = currentUser.UserId!
            });
        }

        if (!isFavorite && existingFavorite is not null)
        {
            db.TodoListFavorites.Remove(existingFavorite);
        }

        await db.SaveChangesAsync(cancellationToken);

        var ownerEmail = await db.Users
            .Where(u => u.Id == list.UserId)
            .Select(u => u.Email)
            .FirstOrDefaultAsync(cancellationToken);

        return list.ToDto(ownerEmail, isFavorite);
    }
}
