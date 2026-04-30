using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.Part;
using TT.Application.Managers;
using TT.Domain.Enums;

namespace TT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer, TenantRole.Teknisyen)]
    public class PartsController : ControllerBase
    {
        private readonly IPartManager _partManager;

        public PartsController(IPartManager partManager)
        {
            _partManager = partManager;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            IEnumerable<PartReadDto>? result = await _partManager.GetAllAsync();
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            PartReadDto? result = await _partManager.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PartCreateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            PartReadDto? result = await _partManager.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] PartUpdateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            PartReadDto? result = await _partManager.UpdateAsync(dto);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _partManager.DeleteAsync(new PartDeleteDto { Id = id });
            return NoContent();
        }
    }
}
