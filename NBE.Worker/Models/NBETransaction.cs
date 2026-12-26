namespace NBE.Worker.Models;

public class NBETransaction
{
    public long TransactionID { get; set; }

    public string TransactionReference { get; set; } = string.Empty;

    public string TransactionData { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public int RetryCount { get; set; }

    public DateTime CreatedAt { get; set; }
}
