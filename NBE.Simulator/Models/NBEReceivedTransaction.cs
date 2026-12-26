namespace NBE.Simulator.Models;

public class NBEReceivedTransaction
{
    public long NBETransactionID { get; set; }

    public string TransactionReference { get; set; } = string.Empty;

    public string AccountNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Currency { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string? ResponseCode { get; set; }

    public string? ResponseMessage { get; set; }

    public DateTime ReceivedAt { get; set; }

    public DateTime? ProcessedAt { get; set; }
}
