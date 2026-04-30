using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.RepairItem;
using TT.Application.Managers;
using TT.Domain.Enums;

namespace TT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Teknisyen, TenantRole.Kasiyer)]
    public class RepairItemsController : ControllerBase
    {
        private readonly IRepairItemManager _manager;

        public RepairItemsController(IRepairItemManager manager)
        {
            _manager = manager;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _manager.GetAllAsync());

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            RepairItemReadDto? result = await _manager.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] RepairItemCreateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            RepairItemReadDto? result = await _manager.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] RepairItemUpdateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            return Ok(await _manager.UpdateAsync(dto));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _manager.DeleteAsync(new RepairItemDeleteDto { Id = id });
            return NoContent();
        }
    }
}
