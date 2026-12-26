namespace NBE.Simulator.DTOs;

public class NBETransactionSubmissionRequest
{
    public string TransactionReference { get; set; } = string.Empty;

    public string AccountNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Currency { get; set; } = string.Empty;
}
