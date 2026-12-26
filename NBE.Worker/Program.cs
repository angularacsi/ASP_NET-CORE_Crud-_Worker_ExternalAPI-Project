using Microsoft.Data.SqlClient;
using NBE.Worker;
using NBE.Worker.Data;

var builder = Host.CreateApplicationBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("Database connection string is missing.");
}
builder.Services.AddHttpClient();

builder.Services.AddHttpClient();
builder.Services.AddSingleton(connectionString);

// Register the NBETransactionRepository as a singleton service
builder.Services.AddSingleton<NBETransactionRepository>();

builder.Services.AddHostedService<Worker>();

var host = builder.Build();

host.Run();
