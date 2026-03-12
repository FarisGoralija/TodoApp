namespace TodoApp.Api.Constants;

public static class ValidationConstants
{
    public const int MaxTitleLength = 200;
    public const int MaxDescriptionLength = 500;
    public const int MaxListDescriptionLength = 1000;
    public const int MaxTodoDescriptionLength = 2000;
    public const int MaxFullNameLength = 200;
}

public static class ErrorMessages
{
    public const string TodoListNotFound = "TodoList not found.";
    public const string TodoNotFound = "Todo not found.";
    public const string ListNotFound = "List not found";
    public const string NoWriteAccessToList = "You do not have write access to this list.";
    public const string NoWriteAccessToTodo = "You do not have write access to this Todo.";
    public const string NoAccessToTodo = "Cannot access this Todo.";
    public const string NoAccessToList = "You do not have access to this list.";
    public const string OnlyOwnerCanDeleteTodos = "Only the list owner can delete todos.";
    public const string OnlyOwnerCanDeleteLists = "Only the list owner can delete lists.";
    public const string CannotAccessAnotherUsersList = "You cannot access another user's list";
    public const string AccessLevelMustBeSpecified = "AccessLevel must be specified.";
}
