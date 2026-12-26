using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NBE.Simulator.Data;
using NBE.Simulator.DTOs;

namespace NBE.Simulator.Controllers;

[ApiController]
[Route("api/transactions")]
public class TransactionsController : ControllerBase
{
    private readonly NBETransactionRepository _repository;

    public TransactionsController(NBETransactionRepository repository)
    {
        _repository = repository;
    }

    [HttpPost("submit")]
    [Authorize]
    public async Task<IActionResult> SubmitTransaction(
        [FromBody] NBETransactionSubmissionRequest request
    )
    {
        Console.WriteLine(
            $"Received transaction: Reference={request.TransactionReference}, "
                + $"Account={request.AccountNumber}, Amount={request.Amount}, "
                + $"Currency={request.Currency}"
        );
        var result = await _repository.InsertReceivedTransactionAsync(request);

        // Case 1: Reference exists, but transaction data is different
        if (result.AlreadyExists && !result.SameData)
        {
            return Conflict(
                new
                {
                    nbeTransactionID = result.TransactionID,
                    transactionReference = request.TransactionReference,
                    status = "Rejected",
                    responseCode = "DUPLICATE_REFERENCE",
                    responseMessage = "Transaction reference already exists with different transaction data.",
                }
            );
        }

        // Case 2: Reference exists with identical transaction data
        if (result.AlreadyExists && result.SameData)
        {
            return Ok(
                new
                {
                    nbeTransactionID = result.TransactionID,
                    transactionReference = request.TransactionReference,
                    status = "Received",
                    responseCode = "00",
                    responseMessage = "Transaction was already received successfully.",
                }
            );
        }

        // Case 3: New transaction
        return Ok(
            new
            {
                nbeTransactionID = result.TransactionID,
                transactionReference = request.TransactionReference,
                status = "Received",
                responseCode = "00",
                responseMessage = "Transaction received successfully.",
            }
        );
    }
}
