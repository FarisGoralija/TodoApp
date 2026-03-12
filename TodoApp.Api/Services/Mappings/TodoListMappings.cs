using TodoApp.Api.Dtos.TodoListDtos;
using TodoApp.Api.Models;

namespace TodoApp.Api.Services.Mappings;

public static class TodoListMappings
{
    public static TodoListDto ToDto(this TodoList list, string? ownerEmail = null, bool isFavorite = false)
    {
        return new TodoListDto
        {
            Id = list.Id,
            Title = list.Title,
            Description = list.Description,
            CreatedAt = list.CreatedAt,
            OwnerEmail = ownerEmail,
            IsFavorite = isFavorite
        };
    }
}
