using TodoApp.Api.Dtos.TodoDtos;

namespace TodoApp.Api.Dtos.TodoListDtos;

public class TodoListWithTodosDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string? OwnerEmail { get; set; }
    public bool IsFavorite { get; set; }
    public List<TodoDto> Todos { get; set; } = [];
}
