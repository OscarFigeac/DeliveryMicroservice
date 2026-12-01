using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ShipmentService.DTOs;
using ShipmentService.Security;
using ShipmentService.Services;

namespace ShipmentService.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private const string DualAuthSchemes = $"{JwtBearerDefaults.AuthenticationScheme},{ApiKeyAuthenticationHandler.SchemeName}";
        private readonly IShipmentService _shipmentService;

        public OrdersController(IShipmentService shipmentService)
        {
            _shipmentService = shipmentService;
        }

        [Authorize(AuthenticationSchemes = DualAuthSchemes)]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<OrderResponseDto>>> GetAll()
        {
            var orders = await _shipmentService.GetAllOrdersAsync();
            return Ok(orders);
        }

        [Authorize(AuthenticationSchemes = DualAuthSchemes)]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<OrderResponseDto>> GetById(int id)
        {
            var order = await _shipmentService.GetOrderByIdAsync(id);
            return order is null ? NotFound() : Ok(order);
        }

        [AllowAnonymous]
        [HttpGet("track/{trackingCode}")]
        public async Task<ActionResult<OrderResponseDto>> TrackByCode(string trackingCode)
        {
            var order = await _shipmentService.GetOrderByTrackingCodeAsync(trackingCode);
            return order is null ? NotFound() : Ok(order);
        }

        // accessible by authenticated users (JWT) OR external users (X-Api-Key)
        [Authorize(AuthenticationSchemes = DualAuthSchemes)]
        [HttpPost]
        public async Task<ActionResult<OrderResponseDto>> Create([FromBody] CreateOrderDto dto)
        {
            var created = await _shipmentService.CreateOrderAsync(dto);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }

        [Authorize(Roles = "Admin,Dispatcher")]
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] UpdateOrderDto dto)
        {
            var updated = await _shipmentService.UpdateOrderAsync(id, dto);
            return updated ? NoContent() : NotFound();
        }

        //cross service endpoint: validates in FleetService and marks status
        [Authorize(Roles = "Admin,Dispatcher")]
        [HttpPut("{orderId:int}/assign/{vehicleId:int}")]
        public async Task<ActionResult<OrderResponseDto>> AssignVehicle(int orderId, int vehicleId)
        {
            var (result, error) = await _shipmentService.AssignVehicleAsync(orderId, vehicleId);
            if (error is not null)
                return BadRequest(new ProblemDetails { Title = "Vehicle assignment failed", Detail = error });

            return Ok(result);
        }

        //cross service endpoint: marks order as delivered and frees the vehicle in FleetService
        [Authorize(Roles = "Admin,Dispatcher,Driver")]
        [HttpPatch("{id:int}/deliver")]
        public async Task<ActionResult<OrderResponseDto>> MarkDelivered(int id)
        {
            var (result, error) = await _shipmentService.MarkOrderDeliveredAsync(id);
            if (error is not null)
                return BadRequest(new ProblemDetails { Title = "Delivery completion failed", Detail = error });

            return Ok(result);
        }

        [Authorize(Roles = "Admin,Dispatcher")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _shipmentService.DeleteOrderAsync(id);
            return deleted ? NoContent() : NotFound();
        }
    }
}
