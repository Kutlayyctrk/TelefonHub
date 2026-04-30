using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.Device;
using TT.Application.Managers;
using TT.Domain.Enums;

namespace TT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    public class DevicesController : ControllerBase
    {
        private readonly IDeviceManager _manager;

        public DevicesController(IDeviceManager manager)
        {
            _manager = manager;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _manager.GetAllAsync());

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            DeviceReadDto? result = await _manager.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] DeviceCreateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            DeviceReadDto? result = await _manager.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] DeviceUpdateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            return Ok(await _manager.UpdateAsync(dto));
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                await _manager.DeleteAsync(new DeviceDeleteDto { Id = id });
                return NoContent();
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }
    }
}
