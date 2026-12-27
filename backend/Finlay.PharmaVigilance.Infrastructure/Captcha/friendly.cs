using System.Net.Http.Json;
using System.Text.Json;
using Finlay.PharmaVigilance.Application.IServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Finlay.PharmaVigilance.Infrastructure.Captcha;

public class FriendlyCaptchaService(
    IConfiguration configuration, HttpClient http, ILogger<FriendlyCaptchaService> logger) : ICaptchaService
{
    public async Task<CaptchaResult> VerifyAsync(string? token)
    {
        var apiKey = configuration["FriendlyCaptcha:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(token))
            return CaptchaResult.Unavailable;

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, configuration["FriendlyCaptcha:VerifyUrl"]
                ?? "https://global.frcapi.com/api/v2/captcha/siteverify")
            {
                Content = JsonContent.Create(new { response = token, sitekey = configuration["FriendlyCaptcha:SiteKey"] })
            };
            request.Headers.Add("X-API-Key", apiKey);

            using var response = await http.SendAsync(request);
            if ((int)response.StatusCode >= 500)
                return CaptchaResult.Unavailable;

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (json.RootElement.TryGetProperty("success", out var success) && success.GetBoolean())
                return CaptchaResult.Valid;

            logger.LogWarning("Friendly Captcha rejected the token (HTTP {Status})", (int)response.StatusCode);
            // 401 and 403 mean that OUR key is wrong; people must not pay for that.
            return (int)response.StatusCode is 401 or 403 ? CaptchaResult.Unavailable : CaptchaResult.Rejected;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            logger.LogWarning("Friendly Captcha could not be reached");
            return CaptchaResult.Unavailable;
        }
    }
}
