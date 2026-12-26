using Microsoft.Data.SqlClient;
using NBE.Worker.Models;

namespace NBE.Worker.Data;

public class NBETransactionRepository
{
    private readonly string _connectionString;

    public NBETransactionRepository(string connectionString)
    {
        _connectionString = connectionString;
    }

    public async Task<List<NBETransaction>> GetPendingTransactionsAsync(
        CancellationToken cancellationToken
    )
    {
        var transactions = new List<NBETransaction>();

        const string query =
            @"
            SELECT
                TransactionID,
                TransactionReference,
                TransactionData,
                Status,
                RetryCount,
                CreatedAt
            FROM dbo.t_NBETransactions
            WHERE Status = 'Pending'
            ORDER BY CreatedAt ASC;";

        await using var connection = new SqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(query, connection);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            var transaction = new NBETransaction
            {
                TransactionID = reader.GetInt64(reader.GetOrdinal("TransactionID")),

                TransactionReference = reader.GetString(reader.GetOrdinal("TransactionReference")),

                TransactionData = reader.GetString(reader.GetOrdinal("TransactionData")),

                Status = reader.GetString(reader.GetOrdinal("Status")),

                RetryCount = reader.GetInt32(reader.GetOrdinal("RetryCount")),

                CreatedAt = reader.GetDateTime(reader.GetOrdinal("CreatedAt")),
            };

            transactions.Add(transaction);
        }

        return transactions;
    }

    // i wanted to add the method which updates as the transaction is claimed by the worker but i will do that later as i want to first test the worker and see if it is able to read the pending transactions from the database
    public async Task<bool> ClaimTransactionAsync(
        long transactionID,
        CancellationToken cancellationToken
    )
    {
        const string query =
            @"
        UPDATE dbo.t_NBETransactions
        SET
            Status = 'Processing',
            ProcessingStartedAt = SYSUTCDATETIME(),
            LastAttemptAt = SYSUTCDATETIME(),
            UpdatedAt = SYSUTCDATETIME()
        WHERE
            TransactionID = @TransactionID
            AND Status = 'Pending';";

        await using var connection = new SqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@TransactionID", transactionID);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);

        return affectedRows == 1;
    }

    // i will also add the method which updates the transaction as completed or failed after the worker has processed it but i will do that later as i want to first test the worker and see if it is able to read the pending transactions from the database
    public async Task<bool> MarkTransactionAsSentAsync(
        long transactionID,
        CancellationToken cancellationToken
    )
    {
        const string query =
            @"
        UPDATE dbo.t_NBETransactions
        SET
            Status = 'Sent',
            SentAt = SYSUTCDATETIME(),
            UpdatedAt = SYSUTCDATETIME()
        WHERE
            TransactionID = @TransactionID
            AND Status = 'Processing';";

        await using var connection = new SqlConnection(_connectionString);

        await connection.OpenAsync(cancellationToken);

        await using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@TransactionID", transactionID);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);

        return affectedRows == 1;
    }
}
