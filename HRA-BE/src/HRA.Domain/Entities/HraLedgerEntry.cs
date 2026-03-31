using HRA.Domain.Common;

namespace HRA.Domain.Entities;

/// <summary>
/// Double-entry style HRA ledger for tracking contributions and debits.
/// This is the financial backbone — every balance-affecting operation creates an entry.
/// </summary>
public class HraLedgerEntry : BaseEntity
{
    public string TransactionType { get; set; } = string.Empty; // "Contribution", "ClaimDebit", "Rollover", "Adjustment"
    public decimal Amount { get; set; } // Positive = credit, Negative = debit
    public decimal RunningBalance { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? ReferenceId { get; set; } // ClaimId or contribution batch ID

    // Foreign key
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
}
