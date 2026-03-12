using System.ComponentModel.DataAnnotations;

namespace TodoApp.Api.Dtos.TodoListDtos;

public class TodoListDto
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }

    public DateTime CreatedAt { get; set; }
    public string? OwnerEmail { get; set; }
    public bool IsFavorite { get; set; }
}