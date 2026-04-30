using TT.Application.DTOs.TodoItem;
using TT.Domain.Entities;

namespace TT.Application.Managers
{
    public interface ITodoItemManager : IManager<TodoItem, TodoItemCreateDto, TodoItemUpdateDto, TodoItemDeleteDto, TodoItemReadDto>
    {
        Task<int> GetPendingCountAsync();
    }
}
