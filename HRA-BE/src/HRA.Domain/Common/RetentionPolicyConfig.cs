namespace HRA.Domain.Common;

public enum StorageTier
{
    Hot,
    Cool,
    Archive
}

public class RetentionPolicyConfig
{
    public string Category { get; set; } = string.Empty;
    public string DataType { get; set; } = string.Empty;
    public int RetentionYears { get; set; }
    public StorageTier TargetStorageTier { get; set; }
    public string Description { get; set; } = string.Empty;
}

public static class DefaultRetentionPolicies
{
    public static IReadOnlyList<RetentionPolicyConfig> GetPolicies() => new List<RetentionPolicyConfig>
    {
        new() { Category = "PHI", DataType = "Claim records + EOBs", RetentionYears = 10, TargetStorageTier = StorageTier.Archive, Description = "IRS audit / legal protection" },
        new() { Category = "PHI", DataType = "Employee health data", RetentionYears = 10, TargetStorageTier = StorageTier.Archive },
        new() { Category = "PHI", DataType = "Appointment records", RetentionYears = 7, TargetStorageTier = StorageTier.Archive },
        new() { Category = "PHI", DataType = "Insurance enrollment docs", RetentionYears = 10, TargetStorageTier = StorageTier.Archive },
        
        new() { Category = "Logs", DataType = "Auth / access logs (HIPAA)", RetentionYears = 7, TargetStorageTier = StorageTier.Archive },
        new() { Category = "Logs", DataType = "API gateway logs", RetentionYears = 0, TargetStorageTier = StorageTier.Hot, Description = "90 days retention" },
        new() { Category = "Logs", DataType = "Payment transaction logs", RetentionYears = 10, TargetStorageTier = StorageTier.Archive },
        
        new() { Category = "Legal", DataType = "HRA plan documents (ERISA)", RetentionYears = 10, TargetStorageTier = StorageTier.Archive },
        new() { Category = "Legal", DataType = "1094-C / 1095-C filings", RetentionYears = 10, TargetStorageTier = StorageTier.Archive }
    };
}
