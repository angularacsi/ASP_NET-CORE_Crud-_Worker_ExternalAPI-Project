using Crud.Dtos;
using Crud.Exceptions;
using Crud.Interfaces;
using Crud.Models;
using Crud.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Moq;

namespace Crud.Tests;

public class AuthServiceTests
{
    private readonly Mock<IAuthRepository> _authRepositoryMock;
    private readonly Mock<IPasswordHasher<User>> _passwordHasherMock;
    private readonly Mock<IConfiguration> _configurationMock;
    private readonly Mock<IRefreshTokenRepository> _refreshTokenRepositoryMock;
    private readonly Mock<ILogger<AuthService>> _loggerMock;

    private readonly RefreshTokenService _refreshTokenService;

    public AuthServiceTests()
    {
        _authRepositoryMock = new Mock<IAuthRepository>();
        _passwordHasherMock = new Mock<IPasswordHasher<User>>();
        _configurationMock = new Mock<IConfiguration>();
        _refreshTokenRepositoryMock = new Mock<IRefreshTokenRepository>();
        _loggerMock = new Mock<ILogger<AuthService>>();

        _refreshTokenService = new RefreshTokenService();
    }

    [Fact]
    public async Task LoginAsync_WithIncorrectPassword_ShouldThrowInvalidCredentialsException()
    {
        // Arrange

        var testUser = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashed-password",
            Role = "User",
            IsActive = true,
        };

        var loginDto = new LoginDto { Username = "testuser", Password = "wrong-password" };

        // Configure repository mock
        _authRepositoryMock
            .Setup(r => r.GetUserByUsernameAsync("testuser"))
            .ReturnsAsync(testUser);

        // Configure password hasher mock
        _passwordHasherMock
            .Setup(p => p.VerifyHashedPassword(testUser, testUser.PasswordHash, "wrong-password"))
            .Returns(PasswordVerificationResult.Failed);

        // Create AuthService
        var authService = new AuthService(
            _authRepositoryMock.Object,
            _passwordHasherMock.Object,
            _configurationMock.Object,
            _refreshTokenRepositoryMock.Object,
            _refreshTokenService,
            _loggerMock.Object
        );

        // Act & Assert

        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            authService.LoginAsync(loginDto)
        );
        //we need to varify that our mocks are called with the expected parameters and the expected number of times. We can do this using the Verify method provided by Moq.
        _authRepositoryMock.Verify(r => r.GetUserByUsernameAsync("testuser"), Times.Once);
        _passwordHasherMock.Verify(
            p => p.VerifyHashedPassword(testUser, testUser.PasswordHash, "wrong-password"),
            Times.Once
        );
    }

    [Fact]
    public async Task LoginAsync_WithNonExistingUsername_ShouldThrowInvalidCredentialsException()
    {
        // Arrange

        var loginDto = new LoginDto { Username = "unknownuser", Password = "somepassword" };

        // Configure repository to return null
        _authRepositoryMock
            .Setup(r => r.GetUserByUsernameAsync("unknownuser"))
            .ReturnsAsync((User?)null);

        // Create AuthService
        var authService = new AuthService(
            _authRepositoryMock.Object,
            _passwordHasherMock.Object,
            _configurationMock.Object,
            _refreshTokenRepositoryMock.Object,
            _refreshTokenService,
            _loggerMock.Object
        );

        // Act & Assert

        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            authService.LoginAsync(loginDto)
        );

        // Verify

        _authRepositoryMock.Verify(r => r.GetUserByUsernameAsync("unknownuser"), Times.Once);

        _passwordHasherMock.Verify(
            p => p.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never
        );
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ShouldReturnLoginResponseDto()
    {
        // Arrange

        var testUser = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashed-password",
            Role = "User",
            IsActive = true,
        };

        var loginDto = new LoginDto { Username = "testuser", Password = "correct-password" };

        // 1. Find an active user
        _authRepositoryMock
            .Setup(r => r.GetUserByUsernameAsync("testuser"))
            .ReturnsAsync(testUser);

        // 2. Verify the password successfully
        _passwordHasherMock
            .Setup(p => p.VerifyHashedPassword(testUser, testUser.PasswordHash, "correct-password"))
            .Returns(PasswordVerificationResult.Success);

        // 3. Read JWT configuration
        _configurationMock
            .Setup(c => c["Jwt:Key"])
            .Returns("super-secret-key-that-is-long-enough-32chars!");
        _configurationMock.Setup(c => c["Jwt:Issuer"]).Returns("TestIssuer");
        _configurationMock.Setup(c => c["Jwt:Audience"]).Returns("TestAudience");
        _configurationMock.Setup(c => c["Jwt:DurationInMinutes"]).Returns("60");

        // 4 & 5. Generate and save a refresh token (AddAsync is called once)
        _refreshTokenRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<RefreshToken>()))
            .Returns(Task.CompletedTask);

        var authService = new AuthService(
            _authRepositoryMock.Object,
            _passwordHasherMock.Object,
            _configurationMock.Object,
            _refreshTokenRepositoryMock.Object,
            _refreshTokenService,
            _loggerMock.Object
        );

        // Act

        var result = await authService.LoginAsync(loginDto);

        // Assert

        // 6. Return a LoginResponseDto
        Assert.NotNull(result);
        Assert.IsType<LoginResponseDto>(result);
        Assert.False(string.IsNullOrWhiteSpace(result.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(result.RefreshToken));
        Assert.True(result.ExpiresAt > DateTime.UtcNow);

        // Verify all steps were called
        _authRepositoryMock.Verify(r => r.GetUserByUsernameAsync("testuser"), Times.Once);
        _passwordHasherMock.Verify(
            p => p.VerifyHashedPassword(testUser, testUser.PasswordHash, "correct-password"),
            Times.Once
        );
        _refreshTokenRepositoryMock.Verify(r => r.AddAsync(It.IsAny<RefreshToken>()), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_WithInactiveUser_ShouldThrowInactiveAccountException()
    {
        // Arrange

        var inactiveUser = new User
        {
            Id = 2,
            Username = "inactiveuser",
            Email = "inactive@example.com",
            PasswordHash = "hashed-password",
            Role = "User",
            IsActive = false,
        };

        var loginDto = new LoginDto { Username = "inactiveuser", Password = "somepassword" };

        _authRepositoryMock
            .Setup(r => r.GetUserByUsernameAsync("inactiveuser"))
            .ReturnsAsync(inactiveUser);

        var authService = new AuthService(
            _authRepositoryMock.Object,
            _passwordHasherMock.Object,
            _configurationMock.Object,
            _refreshTokenRepositoryMock.Object,
            _refreshTokenService,
            _loggerMock.Object
        );

        // Act & Assert

        await Assert.ThrowsAsync<InactiveAccountException>(() => authService.LoginAsync(loginDto));

        // Verify

        _authRepositoryMock.Verify(r => r.GetUserByUsernameAsync("inactiveuser"), Times.Once);

        _passwordHasherMock.Verify(
            p => p.VerifyHashedPassword(It.IsAny<User>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never
        );
    }

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ShouldReturnTokens()
    {
        // Arrange

        var testUser = new User
        {
            Id = 1,
            Username = "testuser",
            Email = "test@example.com",
            PasswordHash = "hashed-password",
            Role = "User",
            IsActive = true,
        };

        var loginDto = new LoginDto { Username = "testuser", Password = "correct-password" };

        // 1. Repository finds the user
        _authRepositoryMock
            .Setup(r => r.GetUserByUsernameAsync("testuser"))
            .ReturnsAsync(testUser);

        // 2. Password verification succeeds
        _passwordHasherMock
            .Setup(p => p.VerifyHashedPassword(testUser, testUser.PasswordHash, "correct-password"))
            .Returns(PasswordVerificationResult.Success);

        // 3. Provide JWT configuration
        _configurationMock
            .Setup(c => c["Jwt:Key"])
            .Returns("ThisIsATestOnlySecretKeyWithAtLeast32Characters!");

        _configurationMock.Setup(c => c["Jwt:DurationInMinutes"]).Returns("15");

        _configurationMock.Setup(c => c["Jwt:Issuer"]).Returns("CrudApi");

        _configurationMock.Setup(c => c["Jwt:Audience"]).Returns("CrudApiUsers");

        // 4. Allow refresh token to be saved
        _refreshTokenRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<RefreshToken>()))
            .Returns(Task.CompletedTask);

        // Create AuthService
        var authService = new AuthService(
            _authRepositoryMock.Object,
            _passwordHasherMock.Object,
            _configurationMock.Object,
            _refreshTokenRepositoryMock.Object,
            _refreshTokenService,
            _loggerMock.Object
        );

        // Act
        var result = await authService.LoginAsync(loginDto);

        // Assert
        Assert.NotNull(result);
        Assert.False(string.IsNullOrEmpty(result.AccessToken));
        Assert.False(string.IsNullOrEmpty(result.RefreshToken));

        // Verify dependencies were called
        _authRepositoryMock.Verify(r => r.GetUserByUsernameAsync("testuser"), Times.Once);

        _passwordHasherMock.Verify(
            p => p.VerifyHashedPassword(testUser, testUser.PasswordHash, "correct-password"),
            Times.Once
        );

        _refreshTokenRepositoryMock.Verify(r => r.AddAsync(It.IsAny<RefreshToken>()), Times.Once);
    }
}
