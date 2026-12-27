namespace Finlay.PharmaVigilance.Application.IServices;

public enum CaptchaResult
{
    Valid,
    Rejected,

    /// <summary>There is no token or the service cannot be reached: other limits apply instead.</summary>
    Unavailable
}

public interface ICaptchaService
{
    Task<CaptchaResult> VerifyAsync(string? token);
}
