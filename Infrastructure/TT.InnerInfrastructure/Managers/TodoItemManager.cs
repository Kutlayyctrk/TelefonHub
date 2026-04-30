using AutoMapper;
using TT.Application.DTOs.TodoItem;
using TT.Application.Managers;
using TT.Application.Services;
using TT.Contract.Repositories;
using TT.Domain.Entities;

namespace TT.InnerInfrastructure.Managers
{
    public class TodoItemManager : BaseManager<TodoItem, TodoItemCreateDto, TodoItemUpdateDto, TodoItemDeleteDto, TodoItemReadDto>, ITodoItemManager
    {
        public TodoItemManager(ITodoItemRepository repository, IUnitOfWork unitOfWork, IMapper mapper, ITenantResolver tenantResolver)
            : base(repository, unitOfWork, mapper, tenantResolver)
        {
        }

        public async Task<int> GetPendingCountAsync()
        {
            return await _repository.CountAsync(t => !t.IsCompleted);
        }
    }
}
