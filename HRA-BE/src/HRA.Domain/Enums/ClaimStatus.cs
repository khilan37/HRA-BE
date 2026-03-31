namespace HRA.Domain.Enums;

public enum ClaimStatus
{
    Draft = 0,
    Submitted = 1,
    UnderReview = 2,
    Approved = 3,
    Denied = 4,
    FlaggedForReview = 5,
    PaymentPending = 6,
    PaymentCompleted = 7,
    Appealed = 8
}
