using System.Net;
using System.Net.Http.Json;
using Crud.Dtos;
using Crud.Tests.Infrastructure;

namespace Crud.Tests.Integration;

public class AuthIntegrationTests
{
    [Fact]
    public async Task RegisterUser_WithValidData_ReturnsOk()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory();
        using var client = factory.CreateClient();

        var registerDto = new RegisterDto
        {
            Username = "integration_user_01",
            Email = "integration01@example.com",
            Password = "Password123!",
        };

        // Act
        var response = await client.PostAsJsonAsync("/api/RegisterUser", registerDto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
