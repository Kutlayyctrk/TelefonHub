using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.DeviceBrand;
using TT.Application.Managers;
using TT.Domain.Enums;

namespace TT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    public class DeviceBrandsController : ControllerBase
    {
        private readonly IDeviceBrandManager _manager;

        public DeviceBrandsController(IDeviceBrandManager manager)
        {
            _manager = manager;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _manager.GetAllAsync());

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            DeviceBrandReadDto? result = await _manager.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] DeviceBrandCreateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            DeviceBrandReadDto? result = await _manager.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] DeviceBrandUpdateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            return Ok(await _manager.UpdateAsync(dto));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _manager.DeleteAsync(new DeviceBrandDeleteDto { Id = id });
            return NoContent();
        }
    }
}
