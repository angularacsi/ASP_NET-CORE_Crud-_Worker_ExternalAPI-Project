using Microsoft.Data.SqlClient;
using NBE.Worker.Data;
using NBE.Worker.DTOs;

namespace NBE.Worker;

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly string _connectionString;
    private readonly HttpClient _httpClient;

    //lets inject the NBETransactionRepository
    private readonly NBETransactionRepository _transactionRepository;
    private readonly IConfiguration _configuration;
    private string? _accessToken;
    private DateTime _tokenExpiresAt;

    public Worker(
        ILogger<Worker> logger,
        string connectionString,
        NBETransactionRepository transactionRepository,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration
    )
    {
        _logger = logger;
        _connectionString = connectionString;
        _transactionRepository = transactionRepository;
        _configuration = configuration;
        _httpClient = httpClientFactory.CreateClient();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("NBE Worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var accessToken = await GetValidAccessTokenAsync();

                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
                    "Bearer",
                    accessToken
                );

                _logger.LogInformation(
                    "Successfully obtained or reused access token from NBE Simulator."
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to obtain access token from NBE Simulator.");

                await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

                continue;
            }

            try
            {
                var pendingTransactions = await _transactionRepository.GetPendingTransactionsAsync(
                    stoppingToken
                );
                _logger.LogInformation(
                    "Found {Count} pending transactions.",
                    pendingTransactions.Count
                );
                foreach (var transaction in pendingTransactions)
                {
                    var claimed = await _transactionRepository.ClaimTransactionAsync(
                        transaction.TransactionID,
                        stoppingToken
                    );

                    _logger.LogInformation(
                        "Claim result for transaction {ID}: {Claimed}",
                        transaction.TransactionID,
                        claimed
                    );

                    if (!claimed)
                    {
                        _logger.LogWarning(
                            "Transaction {ID} with reference {Reference} is already being processed.",
                            transaction.TransactionID,
                            transaction.TransactionReference
                        );

                        continue;
                    }

                    _logger.LogInformation(
                        "Successfully claimed transaction {ID} with reference {Reference}.",
                        transaction.TransactionID,
                        transaction.TransactionReference
                    );
                    // Process the transaction here (e.g., send it to the NBE Simulator API)
                    //deserialize the transaction data to NBETransactionDataDto
                    var transactionData = JsonSerializer.Deserialize<NBETransactionDataDto>(
                        transaction.TransactionData,
                        new JsonSerializerOptions { PropertyNameCaseInsensitive = true }
                    );
                    if (transactionData == null)
                    {
                        _logger.LogError(
                            "Failed to deserialize transaction data for transaction {ID} with reference {Reference}.",
                            transaction.TransactionID,
                            transaction.TransactionReference
                        );

                        continue;
                    }
                    //now lets construct the NBETransactionSubmissionRequest object to send to the simulator
                    var submissionRequest = new NBETransactionSubmissionRequest
                    {
                        TransactionReference = transaction.TransactionReference,
                        AccountNumber = transactionData.AccountNumber,
                        Amount = transactionData.Amount,
                        Currency = transactionData.Currency,
                    };

                    //now lets read the transaction submission endpoint from the configuration
                    var baseUrl = _configuration["SimulatorApi:BaseUrl"];
                    var submissionEndpoint = _configuration[
                        "SimulatorApi:SubmitTransactionEndpoint"
                    ];
                    //lets construct the full url for the submission endpoint
                    var submissionUrl = $"{baseUrl}{submissionEndpoint}";
                    //now lets send the submission request to the simulator
                    var response = await _httpClient.PostAsJsonAsync(
                        submissionUrl,
                        submissionRequest,
                        stoppingToken
                    );
                    if (response.IsSuccessStatusCode)
                    {
                        _logger.LogInformation(
                            "Successfully submitted transaction {ID} with reference {Reference} to the NBE Simulator.",
                            transaction.TransactionID,
                            transaction.TransactionReference
                        );

                        //lets read the response content as NBETransactionSubmissionResponseDto
                        var responseContent =
                            await response.Content.ReadFromJsonAsync<NBETransactionSubmissionResponseDto>(
                                cancellationToken: stoppingToken
                            );
                        if (responseContent == null)
                        {
                            _logger.LogError(
                                "Failed to read response content for transaction {ID} with reference {Reference}.",
                                transaction.TransactionID,
                                transaction.TransactionReference
                            );
                            continue;
                        }
                        //before update the transaction status to "Submitted", lets log the response content
                        _logger.LogInformation(
                            "Response from NBE Simulator for transaction {ID} with reference {Reference}: {Response}",
                            transaction.TransactionID,
                            transaction.TransactionReference,
                            JsonSerializer.Serialize(responseContent)
                        );
                        //update the transaction status to "Submitted" and save the NbeTransactionID, Status, ResponseCode, ResponseMessage
                        var updatedTransaction =
                            await _transactionRepository.MarkTransactionAsSentAsync(
                                transaction.TransactionID,
                                stoppingToken
                            );
                        //now i want to logg what happend on the database after the update since my method returns boolean
                        if (updatedTransaction)
                        {
                            _logger.LogInformation(
                                "Successfully updated transaction {ID} with reference {Reference} to 'Submitted' status.",
                                transaction.TransactionID,
                                transaction.TransactionReference
                            );
                        }
                        else
                        {
                            _logger.LogError(
                                "Failed to update transaction {ID} with reference {Reference} to 'Submitted' status.",
                                transaction.TransactionID,
                                transaction.TransactionReference
                            );
                        }
                    }
                    else
                    {
                        _logger.LogError(
                            "Failed to submit transaction {ID} with reference {Reference} to the NBE Simulator. Status Code: {StatusCode}, Reason: {ReasonPhrase}",
                            transaction.TransactionID,
                            transaction.TransactionReference,
                            response.StatusCode,
                            response.ReasonPhrase
                        );
                        //update the transaction status to "Failed"
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Database connection failed.");
            }

            await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);
        }
    }

    private async Task<string> GetAccessTokenAsync()
    {
        var baseUrl = _configuration["SimulatorApi:BaseUrl"];
        var tokenEndpoint = _configuration["SimulatorApi:TokenEndpoint"];

        var clientId = _configuration["SimulatorApi:ClientId"];
        var clientSecret = _configuration["SimulatorApi:ClientSecret"];

        var request = new TokenRequestDto { ClientId = clientId!, ClientSecret = clientSecret! };

        var response = await _httpClient.PostAsJsonAsync($"{baseUrl}{tokenEndpoint}", request);

        response.EnsureSuccessStatusCode();

        var tokenResponse = await response.Content.ReadFromJsonAsync<TokenResponseDto>();

        if (tokenResponse == null || string.IsNullOrWhiteSpace(tokenResponse.AccessToken))
        {
            throw new InvalidOperationException("Simulator did not return a valid access token.");
        }

        // Store the access token
        _accessToken = tokenResponse.AccessToken;

        // Calculate token expiration time
        _tokenExpiresAt = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresIn);

        return _accessToken;
    }

    //add function to check if the token is expired and refresh it if necessary
    private async Task<string> GetValidAccessTokenAsync()
    {
        if (
            string.IsNullOrWhiteSpace(_accessToken)
            || DateTime.UtcNow >= _tokenExpiresAt.AddMinutes(-2)
        )
        {
            _logger.LogInformation(
                "Access token is missing or approaching expiration. Requesting a new token."
            );

            return await GetAccessTokenAsync();
        }

        return _accessToken;
    }
}
