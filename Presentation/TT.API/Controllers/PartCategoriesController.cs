using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.PartCategory;
using TT.Application.Managers;
using TT.Domain.Enums;

namespace TT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    public class PartCategoriesController : ControllerBase
    {
        private readonly IPartCategoryManager _manager;

        public PartCategoriesController(IPartCategoryManager manager)
        {
            _manager = manager;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _manager.GetAllAsync());

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            PartCategoryReadDto? result = await _manager.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] PartCategoryCreateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            PartCategoryReadDto? result = await _manager.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] PartCategoryUpdateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            return Ok(await _manager.UpdateAsync(dto));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _manager.DeleteAsync(new PartCategoryDeleteDto { Id = id });
            return NoContent();
        }
    }
}
