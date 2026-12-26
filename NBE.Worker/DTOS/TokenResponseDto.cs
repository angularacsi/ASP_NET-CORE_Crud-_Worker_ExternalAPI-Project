namespace NBE.Worker.DTOs;

public class TokenResponseDto
{
    public string AccessToken { get; set; } = string.Empty;

    public string TokenType { get; set; } = string.Empty;

    public int ExpiresIn { get; set; }
}
