using System.ComponentModel.DataAnnotations;
using TodoApp.Api.Models;

namespace TodoApp.Api.Dtos.TodoListDtos;

public class ShareTodoListDto
{
    [Required]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;
    [Required]
    public AccessLevel AccessLevel { get; set; }
}