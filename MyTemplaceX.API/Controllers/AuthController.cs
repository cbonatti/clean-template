using MyTemplaceX.API.Attributes;
using MyTemplaceX.Application.Abstractions.Blob;
using MyTemplaceX.Application.Abstractions.Security;
using MyTemplaceX.Application.Auth.Commands.Login;
using MyTemplaceX.Application.Auth.Commands.Register;
using MyTemplaceX.Application.Auth.Queries.GetSession;
using MyTemplaceX.Application.Auth.Queries.Login;
using MyTemplaceX.Application.Auth.Queries.Register;
using MyTemplaceX.Application.Services.Auths;
using MyTemplaceX.Contracts.Requests.Auth;
using MyTemplaceX.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MyTemplaceX.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    IAuthenticationService authService,
    IUserContext userContext,
    IBlobStorageService blobStorageService,
    ILogger<AuthController> logger) : ControllerBase
{
    private static readonly TimeSpan LoginUserImageSasValidity = TimeSpan.FromMinutes(15);
    [HttpPost("register")]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<RegisterResult>> Register(
        [FromBody] RegisterCommand command,
        CancellationToken cancellationToken = default)
    {
        try
        {
            RegisterResult result = await authService.RegisterAsync(command, cancellationToken);
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Registration failed for email {Email}", command.Email);
            return BadRequest(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            logger.LogWarning(ex, "Invalid registration request");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during registration");
            return StatusCode(500, "An error occurred during registration");
        }
    }

    [HttpPost("login")]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult<LoginResult>> Login(
        [FromBody] LoginCommand command,
        CancellationToken cancellationToken = default)
    {
        try
        {
            LoginResult result = await authService.LoginAsync(command, cancellationToken);
            if (BlobReference.IsBlobReference(result.User.Image))
            {
                string? sasUrl = await blobStorageService.GetReadOnlySasUrlAsync(result.User.Image, LoginUserImageSasValidity, cancellationToken);
                AuthUser userWithSas = result.User with { Image = sasUrl ?? result.User.Image };
                result = result with { User = userWithSas };
            }
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogWarning(ex, "Login failed for email {Email}", command.Email);
            return Unauthorized(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during login");
            return StatusCode(500, "An error occurred during login");
        }
    }

    [HttpPost("logout")]
    [EnableRateLimiting("auth-normal")]
    public async Task<ActionResult> Logout(
        [FromHeader(Name = "Authorization")] string? authorization,
        CancellationToken cancellationToken = default)
    {
        try
        {
            string? sessionToken = ExtractSessionToken(authorization);
            if (string.IsNullOrWhiteSpace(sessionToken))
            {
                return BadRequest(new { error = "Session token is required" });
            }

            await authService.LogoutAsync(sessionToken, cancellationToken);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during logout");
            return StatusCode(500, "An error occurred during logout");
        }
    }

    [HttpPost("verify-email/token")]
    [EnableRateLimiting("auth-normal")]
    public async Task<ActionResult> VerifyEmailWithToken(
        [FromBody] VerifyEmailTokenRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await authService.VerifyEmailWithTokenAsync(request.Token, cancellationToken);
            return Ok();
        }
        catch (NotFoundException ex)
        {
            logger.LogWarning(ex, "Verification token not found");
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Verification failed: {Message}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during email verification");
            return StatusCode(500, "An error occurred during email verification");
        }
    }

    [HttpPost("verify-email/otp")]
    [EnableRateLimiting("auth-normal")]
    public async Task<ActionResult> VerifyEmailWithOtp(
        [FromBody] VerifyEmailOtpRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await authService.VerifyEmailWithOtpAsync(request.Otp, cancellationToken);
            return Ok();
        }
        catch (NotFoundException ex)
        {
            logger.LogWarning(ex, "Invalid verification OTP");
            return NotFound(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error during email verification with OTP");
            return StatusCode(500, "An error occurred during email verification");
        }
    }

    [HttpPost("resend-verification")]
    [EnableRateLimiting("auth-normal")]
    public async Task<ActionResult> ResendVerification(
        [FromBody] ResendVerificationRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await authService.ResendVerificationEmailAsync(request.Email, cancellationToken);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error resending verification email");
            return StatusCode(500, "An error occurred while resending verification email");
        }
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting("auth-strict")]
    public async Task<ActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await authService.SendPasswordResetInstructionsAsync(request.Email, cancellationToken);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error sending password reset instructions");
            return StatusCode(500, "An error occurred while sending password reset instructions");
        }
    }

    [HttpPost("reset-password")]
    [EnableRateLimiting("auth-normal")]
    public async Task<ActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await authService.ResetPasswordAsync(request.RequestId, request.NewPassword, cancellationToken);
            return Ok();
        }
        catch (NotFoundException ex)
        {
            logger.LogWarning(ex, "Reset password request not found");
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Reset password failed: {Message}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (ArgumentException ex)
        {
            logger.LogWarning(ex, "Invalid password");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error resetting password");
            return StatusCode(500, "An error occurred while resetting password");
        }
    }

    [HttpPost("request-email-change")]
    [RequireMember]
    [EnableRateLimiting("auth-normal")]
    public async Task<ActionResult> RequestEmailChange(
        [FromBody] RequestEmailChangeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request == null || string.IsNullOrWhiteSpace(request.NewEmail))
        {
            return BadRequest("New email is required");
        }

        try
        {
            await authService.RequestEmailChangeAsync(userContext.UserId, request.NewEmail, cancellationToken);
            return Ok();
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Email change request failed");
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error requesting email change");
            return StatusCode(500, "An error occurred while requesting email change");
        }
    }

    [HttpPost("change-email")]
    [EnableRateLimiting("auth-normal")]
    public async Task<ActionResult> ChangeEmail(
        [FromBody] ChangeEmailRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await authService.ChangeEmailAsync(request.RequestId, cancellationToken);
            return Ok();
        }
        catch (NotFoundException ex)
        {
            logger.LogWarning(ex, "Change email request not found");
            return NotFound(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            logger.LogWarning(ex, "Change email failed: {Message}", ex.Message);
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error changing email");
            return StatusCode(500, "An error occurred while changing email");
        }
    }

    [HttpGet("sessions")]
    [EnableRateLimiting("auth-normal")]
    public async Task<ActionResult<List<UserSession>>> GetSessions(
        CancellationToken cancellationToken = default)
    {
        try
        {
            // TODO: Get userId from authenticated context when auth middleware is implemented
            return BadRequest(new { error = "This endpoint requires authentication" });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error getting sessions");
            return StatusCode(500, "An error occurred while retrieving sessions");
        }
    }

    [HttpDelete("sessions/{sessionToken}")]
    [EnableRateLimiting("auth-normal")]
    public async Task<ActionResult> DeleteSession(
        string sessionToken,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await authService.DeleteSessionAsync(sessionToken, cancellationToken);
            return Ok();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error deleting session");
            return StatusCode(500, "An error occurred while deleting session");
        }
    }

    private static string? ExtractSessionToken(string? authorization)
    {
        if (string.IsNullOrWhiteSpace(authorization))
        {
            return null;
        }

        if (authorization.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return authorization.Substring(7);
        }

        return authorization;
    }
}
