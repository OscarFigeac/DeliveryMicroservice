using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ShipmentService.DTOs;
using ShipmentService.Services;

namespace ShipmentService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CheckpointsController : ControllerBase
    {
        private readonly IShipmentService _shipmentService;

        public CheckpointsController(IShipmentService shipmentService)
        {
            _shipmentService = shipmentService;
        }

        [HttpGet("order/{orderId:int}")]
        public async Task<ActionResult<IEnumerable<CheckpointResponseDto>>> GetByOrderId(int orderId)
        {
            var checkpoints = await _shipmentService.GetCheckpointsByOrderIdAsync(orderId);
            return Ok(checkpoints);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<CheckpointResponseDto>> GetById(int id)
        {
            var checkpoint = await _shipmentService.GetCheckpointByIdAsync(id);
            return checkpoint is null ? NotFound() : Ok(checkpoint);
        }

        [Authorize(Roles = "Admin,Dispatcher,Driver")]
        [HttpPost]
        public async Task<ActionResult<CheckpointResponseDto>> Create([FromBody] CreateCheckpointDto dto)
        {
            var (result, error) = await _shipmentService.CreateCheckpointAsync(dto);
            if (error is not null)
                return BadRequest(new ProblemDetails { Title = "Checkpoint creation failed", Detail = error });

            return CreatedAtAction(nameof(GetById), new { id = result!.Id }, result);
        }

        [Authorize(Roles = "Admin,Dispatcher")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateCheckpointDto dto)
        {
            var updated = await _shipmentService.UpdateCheckpointAsync(id, dto);
            return updated ? NoContent() : NotFound();
        }

        [Authorize(Roles = "Admin,Dispatcher")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _shipmentService.DeleteCheckpointAsync(id);
            return deleted ? NoContent() : NotFound();
        }
    }
}
