using Crud.Data;
using Crud.Tests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Crud.Tests.Infrastructure;

public class DatabaseConnectionTests
{
    [Fact]
    public async Task CanConnectToTestDatabase()
    {
        // Arrange
        using var factory = new CustomWebApplicationFactory();
        using var scope = factory.Services.CreateScope();

        var dbContext = scope.ServiceProvider.GetRequiredService<APiDbContext>();

        // Act
        var canConnect = await dbContext.Database.CanConnectAsync();
        var databaseName = dbContext.Database.GetDbConnection().Database;

        Assert.Equal("CrudDB_Test", databaseName);
        // Assert
        Assert.True(canConnect);
    }
}
