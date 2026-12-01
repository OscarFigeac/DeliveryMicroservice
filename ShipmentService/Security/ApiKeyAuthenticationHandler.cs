using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace ShipmentService.Security
{
    /*
     * Custom ASP.NET Core authenticator that validates an X-API-Key header against our IdentityService. Basically turning the service into
     * an API for outsiders. 
     * Reference: https://learn.microsoft.com/en-us/aspnet/core/security/authentication/
     */
    public class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "ApiKey";
        private const string HeaderName = "X-Api-Key";
        private readonly IHttpClientFactory _httpClientFactory;

        public ApiKeyAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            IHttpClientFactory httpClientFactory)
            : base(options, logger, encoder)
        {
            _httpClientFactory = httpClientFactory;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(HeaderName, out var apiKeyValues))
                return AuthenticateResult.NoResult();

            var providedKey = apiKeyValues.FirstOrDefault();
            if (string.IsNullOrWhiteSpace(providedKey))
                return AuthenticateResult.Fail("Empty API key provided.");

            var client = _httpClientFactory.CreateClient("IdentityService");
            using var request = new HttpRequestMessage(HttpMethod.Get, "api/auth/apikeys/validate");
            request.Headers.Add(HeaderName, providedKey);

            try
            {
                var response = await client.SendAsync(request);
                if (!response.IsSuccessStatusCode) return AuthenticateResult.Fail("Invalid API key.");

                var claims = new[]
                {
                    new Claim(ClaimTypes.Name, "ExternalPartner"),
                    new Claim(ClaimTypes.Role, "Partner")
                };

                var identity = new ClaimsIdentity(claims, SchemeName);
                var principal = new ClaimsPrincipal(identity);
                var ticket = new AuthenticationTicket(principal, SchemeName);

                return AuthenticateResult.Success(ticket);
            }
            catch (HttpRequestException ex)
            {
                Logger.LogError(ex, "Couldn't reach IdentityService to validate API key.");
                return AuthenticateResult.Fail("Unable to reach IdentityService.");
            }
        }
    }
}
