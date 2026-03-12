namespace TodoApp.Api.Models;

public enum TodoPriority
{
    Low = 1,
    Medium = 2,
    High = 3
}

public class Todo : ISoftDeletable
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime DueDate { get; set; }
    public TodoPriority Priority { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int TodoListId { get; set; }
    public TodoList TodoList { get; set; } = default!;
    
    // Soft delete properties
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }
    
    public void Restore()
    {
        if (!IsDeleted)
            throw new InvalidOperationException("Todo is not deleted, so it cannot be restored.");

        IsDeleted = false;
        DeletedBy = null;
        DeletedAt = null;
    }
    
    public void SoftDelete(string userId)
    {
        if (IsDeleted)
            throw new InvalidOperationException("Todo is already deleted.");

        IsDeleted = true;
        DeletedBy = userId;
        DeletedAt = DateTime.UtcNow;
    }
    
    public void MarkCompleted(bool isCompleted)
    {
        if (IsDeleted)
            throw new InvalidOperationException("Cannot modify a deleted todo.");
            
        IsCompleted = isCompleted;
        CompletedAt = isCompleted ? DateTime.UtcNow : null;
    }
}
