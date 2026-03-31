namespace HRA.Domain.Common;

public enum SlaSeverity
{
    P0,
    P1,
    P2
}

public class SlaMonitorConfig
{
    public SlaSeverity Severity { get; set; }
    public string MetricName { get; set; } = string.Empty;
    public string Threshold { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
}

public static class DefaultSlaMonitors
{
    public static IReadOnlyList<SlaMonitorConfig> GetMonitors() => new List<SlaMonitorConfig>
    {
        // P0 (Critical 24/7)
        new() { Severity = SlaSeverity.P0, MetricName = "ACH payment initiation delay", Threshold = "> 15 min after claim approval", Action = "Page immediately" },
        new() { Severity = SlaSeverity.P0, MetricName = "Claim approval pipeline backlog", Threshold = "> 500 claims OR lag > 30 mins", Action = "Page immediately" },
        new() { Severity = SlaSeverity.P0, MetricName = "Auth service down", Threshold = "> 1 minute of 100% failure", Action = "Page immediately" },
        new() { Severity = SlaSeverity.P0, MetricName = "HIPAA audit log pipeline failure", Threshold = "Gap > 5 min in log stream", Action = "Page immediately" },
        
        // P1 (Business Hours)
        new() { Severity = SlaSeverity.P1, MetricName = "Claim approval latency", Threshold = "p95 > 10 seconds", Action = "Page business hours" },
        new() { Severity = SlaSeverity.P1, MetricName = "API gateway error rate", Threshold = "> 2% 5xx errors over 10 min", Action = "Page business hours" },
        new() { Severity = SlaSeverity.P1, MetricName = "HealthSherpa / EDE API down", Threshold = "> 5 min downtime", Action = "Page business hours" },
        new() { Severity = SlaSeverity.P1, MetricName = "Zocdoc API booking failures", Threshold = "> 10% failure rate / 15 min", Action = "Page business hours" }
    };
}
