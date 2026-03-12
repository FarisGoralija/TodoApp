namespace TodoApp.Api.Models;

public class TodoListFavorite
{
    public int Id { get; set; }
    public int TodoListId { get; set; }
    public string UserId { get; set; } = string.Empty;

    public TodoList TodoList { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}
