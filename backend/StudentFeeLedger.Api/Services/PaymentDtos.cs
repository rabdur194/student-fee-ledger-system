// Services/PaymentDtos.cs

namespace StudentFeeLedger.Api.Services;

public record TakePaymentRequest(
    int StudentId,
    int BranchId,
    long Amount,              // In Taka, must be > 0 and <= Due
    DateTime? ReceivedAtUtc,  // Optional. If empty, use now (UTC). Frontend sends UTC.
    string IdempotencyKey     // uuid from frontend. REQUIRED. Prevents double-click.
);

public record TakePaymentResponse(
    int PaymentId,
    int StudentId,
    long Amount,
    string ReceiptNumber,     // e.g. "003-000006"
    long RemainingDue,        // Due AFTER this payment
    DateTime ReceivedAtUtc
);