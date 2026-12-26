using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Crud.Tests.Infrastructure;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(
            (context, config) =>
            {
                var testSettings = new Dictionary<string, string?>
                {
                    // Test JWT configuration
                    ["Jwt:Key"] = "ThisIsATestOnlySecretKeyWithAtLeast32Characters!",

                    ["Jwt:Issuer"] = "CrudApi",
                    ["Jwt:Audience"] = "CrudApiUsers",
                    ["Jwt:DurationInMinutes"] = "15",

                    // Dedicated test database
                    ["ConnectionStrings:DefaultConnection"] =
                        "Server=DESKTOP-TN7GE0R;Database=CrudDB_Test;Trusted_Connection=True;TrustServerCertificate=True;",
                };

                config.AddInMemoryCollection(testSettings);
            }
        );
    }
}
