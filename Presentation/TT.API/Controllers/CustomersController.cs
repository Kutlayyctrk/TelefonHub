using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TT.Application.Authorization;
using TT.Application.DTOs.Customer;
using TT.Application.Managers;
using TT.Domain.Enums;

namespace TT.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    [RequireTenantRole(TenantRole.Yonetici, TenantRole.Kasiyer)]
    public class CustomersController : ControllerBase
    {
        private readonly ICustomerManager _customerManager;

        public CustomersController(ICustomerManager customerManager)
        {
            _customerManager = customerManager;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            IEnumerable<CustomerReadDto>? result = await _customerManager.GetAllAsync();
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            CustomerReadDto? result = await _customerManager.GetByIdAsync(id);
            return result == null ? NotFound() : Ok(result);
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CustomerCreateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            CustomerReadDto? result = await _customerManager.CreateAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }

        [HttpPut]
        public async Task<IActionResult> Update([FromBody] CustomerUpdateDto dto)
        {
            if (!ModelState.IsValid) return ValidationProblem(ModelState);
            CustomerReadDto? result = await _customerManager.UpdateAsync(dto);
            return Ok(result);
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _customerManager.DeleteAsync(new CustomerDeleteDto { Id = id });
            return NoContent();
        }
    }
}
