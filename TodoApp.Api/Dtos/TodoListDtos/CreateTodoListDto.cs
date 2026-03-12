using System.ComponentModel.DataAnnotations;

namespace TodoApp.Api.Dtos.TodoListDtos;

public class CreateTodoListDto
{
    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }
}