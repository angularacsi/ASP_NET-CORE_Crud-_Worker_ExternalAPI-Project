using Microsoft.Data.SqlClient;
using NBE.Simulator.DTOs;

namespace NBE.Simulator.Data;

public class NBETransactionRepository
{
    private readonly string _connectionString;

    public NBETransactionRepository(IConfiguration configuration)
    {
        _connectionString =
            configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException(
                "NBE Simulator database connection string is missing."
            );
    }

    private SqlConnection CreateConnection()
    {
        return new SqlConnection(_connectionString);
    }

    public async Task<ReceivedTransactionResult> InsertReceivedTransactionAsync(
        NBETransactionSubmissionRequest request
    )
    {
        const string sql =
            @"
        SELECT
            NBETransactionID,
            AccountNumber,
            Amount,
            Currency
        FROM dbo.t_NBEReceivedTransactions
        WHERE TransactionReference = @TransactionReference;
    ";

        await using var connection = CreateConnection();

        await connection.OpenAsync();

        // Step 1: Check whether this reference already exists
        await using var checkCommand = new SqlCommand(sql, connection);

        checkCommand.Parameters.AddWithValue("@TransactionReference", request.TransactionReference);

        await using var reader = await checkCommand.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            var existingTransaction = new ReceivedTransactionResult
            {
                TransactionID = reader.GetInt64(0),
                AlreadyExists = true,
                SameData =
                    reader.GetString(1) == request.AccountNumber
                    && reader.GetDecimal(2) == request.Amount
                    && reader.GetString(3) == request.Currency,
            };

            return existingTransaction;
        }

        await reader.CloseAsync();

        // Step 2: Insert a new transaction
        const string insertSql =
            @"
        INSERT INTO dbo.t_NBEReceivedTransactions
        (
            TransactionReference,
            AccountNumber,
            Amount,
            Currency
        )
        VALUES
        (
            @TransactionReference,
            @AccountNumber,
            @Amount,
            @Currency
        );

        SELECT CAST(SCOPE_IDENTITY() AS BIGINT);
    ";

        await using var insertCommand = new SqlCommand(insertSql, connection);

        insertCommand.Parameters.AddWithValue(
            "@TransactionReference",
            request.TransactionReference
        );

        insertCommand.Parameters.AddWithValue("@AccountNumber", request.AccountNumber);

        insertCommand.Parameters.AddWithValue("@Amount", request.Amount);
        insertCommand.Parameters.AddWithValue("@Currency", request.Currency);

        var result = await insertCommand.ExecuteScalarAsync();

        return new ReceivedTransactionResult
        {
            TransactionID = Convert.ToInt64(result),
            AlreadyExists = false,
            SameData = true,
        };
    }
}
