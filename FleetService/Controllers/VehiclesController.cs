using FleetService.DTOs;
using FleetService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VehiclesController : ControllerBase
    {
        private readonly IFleetManagementService _fleetService;

        public VehiclesController(IFleetManagementService fleetService)
        {
            _fleetService = fleetService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<VehicleResponseDto>>> GetAll()
        {
            var vehicles = await _fleetService.GetAllVehiclesAsync();
            return Ok(vehicles);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<VehicleResponseDto>> GetById(int id)
        {
            var vehicle = await _fleetService.GetVehicleByIdAsync(id);
            return vehicle == null ? NotFound() : Ok(vehicle);
        }

        [Authorize(Roles = "Admin,Dispatcher")]
        [HttpPost]
        public async Task<ActionResult<VehicleResponseDto>> Create([FromBody] CreateVehicleDto dto)
        {
            var (result, error) = await _fleetService.CreateVehicleAsync(dto);
            if (error != null)
                return BadRequest(new ProblemDetails { Title = "Vehicle creation failed", Detail = error });

            return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
        }

        [Authorize(Roles = "Admin,Dispatcher")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateVehicleDto dto)
        {
            var (success, error) = await _fleetService.UpdateVehicleAsync(id, dto);
            if (error != null)
                return BadRequest(new ProblemDetails { Title = "Vehicle update failed", Detail = error });

            return success ? NoContent() : NotFound();
        }

        [HttpPatch("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateVehicleStatusDto dto)
        {
            var updated = await _fleetService.UpdateVehicleStatusAsync(id, dto.Status);
            return updated ? NoContent() : NotFound();
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _fleetService.DeleteVehicleAsync(id);
            return deleted ? NoContent() : NotFound();
        }
    }
}
