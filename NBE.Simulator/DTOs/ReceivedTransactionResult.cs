namespace NBE.Simulator.DTOs;

public class ReceivedTransactionResult
{
    public long TransactionID { get; set; }

    public bool AlreadyExists { get; set; }

    public bool SameData { get; set; }
}
