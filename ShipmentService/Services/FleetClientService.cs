using ShipmentService.DTOs;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ShipmentService.Services
{
    public class FleetClientService : IFleetClientService
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        public FleetClientService(IHttpClientFactory httpClientFactory, IHttpContextAccessor httpContextAccessor)
        {
            _httpClientFactory = httpClientFactory;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<ExternalVehicleDto?> GetVehicleByIdAsync(int vehicleId)
        {
            var client = CreateAuthorizedClient();
            var response = await client.GetAsync($"api/vehicles/{vehicleId}");
            if (!response.IsSuccessStatusCode)
                return null;

            var json = await response.Content.ReadAsStringAsync();
            return JsonSerializer.Deserialize<ExternalVehicleDto>(json, JsonOptions);
        }

        public async Task<bool> UpdateVehicleStatusAsync(int vehicleId, string status)
        {
            var client = CreateAuthorizedClient();
            var response = await client.PatchAsJsonAsync($"api/vehicles/{vehicleId}/status", new { status });
            return response.IsSuccessStatusCode;
        }

        // Helper to create a HttpClient request with auth from the header, since FleetService is protected by IdentityService

        private HttpClient CreateAuthorizedClient()
        {
            var client = _httpClientFactory.CreateClient("FleetService");
            var authHeader = _httpContextAccessor.HttpContext?.Request.Headers.Authorization.FirstOrDefault();

            if (!string.IsNullOrWhiteSpace(authHeader) && AuthenticationHeaderValue.TryParse(authHeader, out var parsed))
            {
                client.DefaultRequestHeaders.Authorization = parsed;
            }

            return client;
        }
    }
}
