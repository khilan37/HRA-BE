namespace HRA.Domain.Enums;

public enum PaymentStatus
{
    Pending = 0,
    Processing = 1,
    Completed = 2,
    Failed = 3,
    Reversed = 4
}

public enum PaymentMethod
{
    ACH = 1,
    Wire = 2,
    DirectDeposit = 3
}
