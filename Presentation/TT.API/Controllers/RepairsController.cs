using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.Repair;
using TT.Application.Managers;
using TT.Domain.Enums;

namespace TT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Teknisyen, TenantRole.Kasiyer)]
    public class RepairsController : ControllerBase
    {
        private readonly IRepairManager _repairManager;

        public RepairsController(IRepairManager repairManager)
        {
            _repairManager = repairManager;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            IEnumerable<RepairReadDto>? result = await _repairManager.GetAllAsync();
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            RepairReadDto? result = await _repairManager.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] RepairCreateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            RepairReadDto? result = await _repairManager.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] RepairUpdateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            RepairReadDto? result = await _repairManager.UpdateAsync(dto);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _repairManager.DeleteAsync(new RepairDeleteDto { Id = id });
            return NoContent();
        }
    }
}
