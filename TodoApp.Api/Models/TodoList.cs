namespace TodoApp.Api.Models;

public class TodoList : ISoftDeletable
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ICollection<Todo> Todos { get; set; } = [];
    public ICollection<TodoListPermission> Permissions { get; set; } = [];
    public ICollection<TodoListFavorite> Favorites { get; set; } = [];
    public string UserId { get; set; } = string.Empty;
    
    // Soft delete properties
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }
    
    public void Restore()
    {
        if (!IsDeleted)
            throw new InvalidOperationException("TodoList is not deleted, so it cannot be restored.");

        IsDeleted = false;
        DeletedBy = null;
        DeletedAt = null;
    }
    
    public void SoftDelete(string userId)
    {
        if (IsDeleted)
            throw new InvalidOperationException("TodoList is already deleted.");

        IsDeleted = true;
        DeletedBy = userId;
        DeletedAt = DateTime.UtcNow;
    }
}
