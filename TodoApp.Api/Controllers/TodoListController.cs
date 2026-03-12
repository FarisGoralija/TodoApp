using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoApp.Api.Dtos.TodoListDtos;
using TodoApp.Api.Dtos.TodoDtos;
using TodoApp.Api.Models;
using TodoApp.Api.Services;

namespace TodoApp.Api.Controllers;

[Authorize]
[Route("api/lists")]
[ApiController]
public class TodoListController(ITodoListService listService, ITodoItemService todoService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<TodoListDto>>> GetAll(CancellationToken cancellationToken = default)
    {
        var lists = await listService.GetAllAsync(cancellationToken);
        return Ok(lists);
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<TodoListWithTodosDto>> GetById(int id, CancellationToken cancellationToken = default)
    {
        var list = await listService.GetByIdAsync(id, cancellationToken);
        return Ok(list);
    }

    [HttpPost]
    public async Task<ActionResult<TodoListDto>> Create([FromBody] CreateTodoListDto listDto, CancellationToken cancellationToken = default)
    {
        var list = await listService.CreateAsync(listDto.Title, listDto.Description, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = list.Id }, list);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<TodoListDto>> Update(int id, [FromBody] TodoListDto listDto, CancellationToken cancellationToken = default)
    {
        var updated = await listService.UpdateAsync(id, listDto.Title, listDto.Description, cancellationToken);
        return Ok(updated);
    }

    [HttpPost("{id}/permissions")]
    public async Task<IActionResult> ManagePermissions(
    int id,
    ShareTodoListDto request,
    CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(typeof(AccessLevel), request.AccessLevel) ||
            request.AccessLevel == AccessLevel.None)
        {
            return BadRequest("AccessLevel must be specified.");
        }
        await listService.ManagePermissions(
            id,
            request.Email,
            request.AccessLevel,
            cancellationToken);
        return Ok();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        await listService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id}/restore")]
    public async Task<ActionResult<TodoListDto>> Restore(int id, CancellationToken cancellationToken = default)
    {
        var restored = await listService.RestoreAsync(id, cancellationToken);
        return Ok(restored);
    }

    [HttpPatch("{id}/favorite")]
    public async Task<ActionResult<TodoListDto>> SetFavorite(int id, [FromBody] bool isFavorite, CancellationToken cancellationToken = default)
    {
        var updated = await listService.SetFavoriteAsync(id, isFavorite, cancellationToken);
        return Ok(updated);
    }

    // Todo endpoints
    [HttpPost("{listId}/todos")]
    public async Task<ActionResult<TodoDto>> CreateTodo(int listId, [FromBody] TodoCreateDto dto, CancellationToken cancellationToken = default)
    {
        var todo = await todoService.CreateTodoAsync(listId, dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = listId }, todo);
    }

    [HttpPut("{listId}/todos/{todoId}")]
    public async Task<ActionResult<TodoDto>> UpdateTodo(int listId, int todoId, [FromBody] TodoUpdateDto dto, CancellationToken cancellationToken = default)
    {
        var updated = await todoService.UpdateTodoAsync(listId, todoId, dto, cancellationToken);
        return Ok(updated);
    }

    [HttpDelete("{listId}/todos/{todoId}")]
    public async Task<ActionResult> DeleteTodo(int listId, int todoId, CancellationToken cancellationToken = default)
    {
        await todoService.DeleteTodoAsync(listId, todoId, cancellationToken);
        return NoContent();
    }

    [HttpPatch("{listId}/todos/{todoId}/complete")]
    public async Task<ActionResult<TodoDto>> UpdateTodoIsCompleted(int listId, int todoId, [FromBody] bool isCompleted, CancellationToken cancellationToken = default)
    {
        var updated = await todoService.UpdateTodoIsCompletedAsync(listId, todoId, isCompleted, cancellationToken);
        return Ok(updated);
    }
}
