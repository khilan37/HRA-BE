using HRA.Domain.Common;
using HRA.Domain.Enums;

namespace HRA.Domain.Entities;

/// <summary>
/// Represents a payment for an approved claim.
/// Immutable audit trail for IRS compliance.
/// </summary>
public class Payment : BaseEntity
{
    public string PaymentReference { get; set; } = string.Empty; // External payment ID (Stripe/ACH)
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; } = PaymentMethod.ACH;
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    // Bank info (tokenized — never store raw account numbers)
    public string? PaymentTokenId { get; set; } // Stripe/Plaid payment method token

    // Timing
    public DateTime? InitiatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime? FailedAt { get; set; }
    public string? FailureReason { get; set; }

    // Idempotency key to prevent double payments
    public string IdempotencyKey { get; set; } = Guid.NewGuid().ToString();

    // Foreign key
    public Guid ClaimId { get; set; }
    public Claim Claim { get; set; } = null!;
}
