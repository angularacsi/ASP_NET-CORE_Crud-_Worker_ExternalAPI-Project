namespace NBE.Worker.DTOs;

public class NBETransactionSubmissionResponseDto
{
    public long NbeTransactionID { get; set; }

    public string TransactionReference { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public string ResponseCode { get; set; } = string.Empty;

    public string ResponseMessage { get; set; } = string.Empty;
}
