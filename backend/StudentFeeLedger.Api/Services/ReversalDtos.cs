namespace StudentFeeLedger.Api.Services;

public record ReversePaymentRequest(
    int PaymentId,
    string Reason,           // REQUIRED. Cashier must write why. e.g. "Wrong amount entered"
    string IdempotencyKey    // Prevents double-reverse on double-click
);

public record ReversePaymentResponse(
    int PaymentId,
    int ReversalId,
    long AmountReversed,
    long NewDue
);