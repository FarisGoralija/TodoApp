namespace TodoApp.Api.Models;

public class TodoListPermission

{
    public int Id { get; set; }
    public int TodoListId { get; set; }
    public TodoList TodoList { get; set; } = default!;
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = default!;
    public AccessLevel AccessLevel { get; set; }

    public bool HasReadAccess => AccessLevel >= AccessLevel.Read;
    public bool HasWriteAccess => AccessLevel >= AccessLevel.Write;
}

public enum AccessLevel
{
    None,
    Read,
    Write
}