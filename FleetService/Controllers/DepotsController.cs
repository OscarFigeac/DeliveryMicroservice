using FleetService.DTOs;
using FleetService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FleetService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DepotsController : ControllerBase
    {
        private readonly IFleetManagementService _fleetService;

        public DepotsController(IFleetManagementService fleetService)
        {
            _fleetService = fleetService;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<DepotResponseDto>>> GetAll()
        {
            var depots = await _fleetService.GetAllDepotsAsync();
            return Ok(depots);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<DepotResponseDto>> GetById(int id)
        {
            var depot = await _fleetService.GetDepotByIdAsync(id);
            return depot == null ? NotFound() : Ok(depot);
        }

        [HttpGet("{id:int}/vehicles")]
        public async Task<ActionResult<IEnumerable<VehicleResponseDto>>> GetDepotVehicles(int id)
        {
            var depot = await _fleetService.GetDepotByIdAsync(id);
            if (depot == null) return NotFound();

            var vehicles = await _fleetService.GetVehiclesByDepotAsync(id);
            return Ok(vehicles);
        }

        [Authorize(Roles = "Admin,Dispatcher")]
        [HttpPost]
        public async Task<ActionResult<DepotResponseDto>> Create([FromBody] CreateDepotDto dto)
        {
            var (result, error) = await _fleetService.CreateDepotAsync(dto);
            if (error != null)
                return Conflict(new ProblemDetails { Title = "Depot creation failed", Detail = error });

            return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
        }

        [Authorize(Roles = "Admin,Dispatcher")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateDepotDto dto)
        {
            var (success, error) = await _fleetService.UpdateDepotAsync(id, dto);
            if (error != null)
                return Conflict(new ProblemDetails { Title = "Depot update failed", Detail = error });

            return success ? NoContent() : NotFound();
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _fleetService.DeleteDepotAsync(id);
            return deleted ? NoContent() : NotFound();
        }
    }
}
