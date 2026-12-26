using Microsoft.AspNetCore.Mvc;
using NBE.Simulator.DTOs;
using NBE.Simulator.Services;

namespace NBE.Simulator.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly ITokenService _tokenService;

    public AuthController(ITokenService tokenService)
    {
        _tokenService = tokenService;
    }

    [HttpPost("token")]
    public IActionResult GenerateToken([FromBody] TokenRequest request)
    {
        var tokenResponse = _tokenService.GenerateToken(request);

        if (tokenResponse == null)
        {
            return Unauthorized(new { message = "Invalid client credentials." });
        }

        return Ok(tokenResponse);
    }
}
