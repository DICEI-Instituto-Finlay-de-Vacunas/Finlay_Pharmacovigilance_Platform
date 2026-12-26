using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Finlay.PharmaVigilance.Application.DTO;
using Finlay.PharmaVigilance.Application.IServices;
using Microsoft.Extensions.Configuration;
using System.Text;
using System.Text.Json;

namespace Finlay.PharmaVigilance.Infrastructure;

public class FriendlyCaptchaService : ICaptchaService
{
    private readonly IConfiguration _config;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<FriendlyCaptchaService> _logger;

    public FriendlyCaptchaService(
        IConfiguration config,
        IHttpClientFactory httpClientFactory,
        IHostEnvironment environment,
        ILogger<FriendlyCaptchaService> logger)
    {
        _config = config;
        _httpClientFactory = httpClientFactory;
        _environment = environment;
        _logger = logger;
    }

    public async Task<bool> VerifyToken(string token)
    {
        // Local development without keys: there is no service to ask.
        if (_environment.IsDevelopment() && string.IsNullOrEmpty(_config["FriendlyCaptcha:ApiKey"]))
            return true;

        try
        {
            var apiKey = _config["FriendlyCaptcha:ApiKey"];
            var siteKey = _config["FriendlyCaptcha:SiteKey"];

            var client = _httpClientFactory.CreateClient();

            client.DefaultRequestHeaders.Add("X-API-Key", apiKey);

            var payload = new
            {
                response = token,
                sitekey = siteKey
            };

            var content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json"
            );

            var response = await client.PostAsync(
                "https://global.frcapi.com/api/v2/captcha/siteverify",
                content
            );

            var json = await response.Content.ReadAsStringAsync();


            var result = JsonSerializer.Deserialize<FriendlyCaptchaResponse>(json);

            if (result?.success != true)
            {
                // The body only carries an error code (no secrets, no personal data).
                _logger.LogWarning("Friendly Captcha rejected the token (HTTP {Status})", (int)response.StatusCode);
                return false;
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Friendly Captcha could not be reached");
            return false;
        }
    }
}