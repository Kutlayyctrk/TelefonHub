using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.DTOs.TodoItem;
using TT.Application.Managers;
using TT.Application.Services;

namespace TT.UI.Controllers
{
    [Authorize]
    public class TodoItemController : Controller
    {
        private readonly ITodoItemManager _todoItemManager;
        private readonly ITenantResolver _tenantResolver;

        public TodoItemController(ITodoItemManager todoItemManager, ITenantResolver tenantResolver)
        {
            _todoItemManager = todoItemManager;
            _tenantResolver = tenantResolver;
        }

        public async Task<IActionResult> Index()
        {
            ViewData["Title"] = "Yap\u0131lacaklar";
            ViewData["Breadcrumb"] = "Yap\u0131lacaklar";
            var items = await _todoItemManager.GetAllAsync();
            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([FromBody] TodoItemCreateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Geçersiz veri." });

            var result = await _todoItemManager.CreateAsync(dto);
            return Ok(new { success = true, data = result });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleComplete([FromBody] TodoItemToggleRequest request)
        {
            var item = await _todoItemManager.GetByIdAsync(request.Id);
            if (item == null)
                return NotFound(new { success = false, message = "Görev bulunamadý." });

            var updateDto = new TodoItemUpdateDto
            {
                Id = item.Id,
                Title = item.Title,
                Description = item.Description,
                DueDate = item.DueDate,
                IsCompleted = !item.IsCompleted
            };

            await _todoItemManager.UpdateAsync(updateDto);
            return Ok(new { success = true, isCompleted = updateDto.IsCompleted });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update([FromBody] TodoItemUpdateDto dto)
        {
            if (!ModelState.IsValid)
                return BadRequest(new { success = false, message = "Geçersiz veri." });

            var existing = await _todoItemManager.GetByIdAsync(dto.Id);
            if (existing == null)
                return NotFound(new { success = false, message = "Görev bulunamadý." });

            await _todoItemManager.UpdateAsync(dto);
            return Ok(new { success = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete([FromBody] TodoItemDeleteDto dto)
        {
            var existing = await _todoItemManager.GetByIdAsync(dto.Id);
            if (existing == null)
                return NotFound(new { success = false, message = "Görev bulunamadý." });

            await _todoItemManager.DeleteAsync(dto);
            return Ok(new { success = true });
        }
    }
}
