using NBE.Simulator.DTOs;

namespace NBE.Simulator.Services;

public interface ITokenService
{
    TokenResponse? GenerateToken(TokenRequest request);
}
