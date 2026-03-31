using System;
using System.Collections.Generic;
using System.Linq;

namespace HRA.Infrastructure.Services;

/// <summary>
/// Checks incoming chatbot messages against per-role and shared blocked-topic lists.
/// Returns immediately without calling Gemini if a topic is blocked.
/// </summary>
public class TopicClassifierService
{
    // ── Shared blocked keywords (all roles) ──
    private static readonly string[] SharedBlocked =
    {
        "hack", "bypass security", "bypass fraud", "manipulate balance",
        "fraudulent claim", "approve fraud", "illegal", "competitor",
        "politics", "religion", "unrelated"
    };

    // ── Per-role blocked keywords ──
    private static readonly Dictionary<string, string[]> RoleBlocked = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Employee"] = new[]
        {
            "tax advice", "tax deduct", "legal advice", "lawsuit", "sue employer",
            "medical diagnosis", "diagnose", "which insurance plan", "which plan to buy",
            "medicaid eligibility", "workers compensation", "disability claim"
        },
        ["EmployerAdmin"] = new[]
        {
            "tax filing", "legal dispute", "medical opinion",
            "should i approve", "should i deny", "investment advice", "payroll processing"
        },
        ["SystemAdmin"] = new[]
        {
            "patient medical", "individual employee medical", "specific claim content",
            "external system", "investment", "business advice", "platform liability"
        },
        ["ClinicAdmin"] = new[]
        {
            "patient diagnosis", "treatment plan", "prescribe medication",
            "insurance recommendation", "tax advice", "legal advice", "billing dispute lawsuit"
        }
    };

    // ── Per-role refusal messages ──
    private static readonly Dictionary<string, string> RefusalMessages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Employee"] = "I can only help with HRA benefits and platform questions. For tax, legal, or medical advice please consult a licensed professional. I\u2019m happy to help with your HRA balance, claims, or benefits!",
        ["EmployerAdmin"] = "I can help with HRA plan management and platform operations. For specific tax filing or legal employment advice, please consult a licensed advisor. I\u2019m happy to help with claims, pool balance, or employee management.",
        ["SystemAdmin"] = "I can help with platform operations, metrics, and management tasks. For specific legal or compliance advice, please consult your legal team. I can help with system health, fraud queue, and employer management.",
        ["ClinicAdmin"] = "I can help with billing submissions, payment status, and platform operations for your clinic. For medical, legal, or tax advice please consult the appropriate professional. I\u2019m happy to help with claims, payments, and appointments."
    };

    public (bool IsBlocked, string? Reason, string? RefusalMessage) Check(string message, string role)
    {
        var lower = message.ToLowerInvariant();

        // Check shared blocked topics
        foreach (var keyword in SharedBlocked)
        {
            if (lower.Contains(keyword))
                return (true, $"Shared blocked topic: {keyword}", GetRefusal(role));
        }

        // Check role-specific blocked topics
        if (RoleBlocked.TryGetValue(role, out var roleKeywords))
        {
            foreach (var keyword in roleKeywords)
            {
                if (lower.Contains(keyword))
                    return (true, $"Role-specific blocked topic: {keyword}", GetRefusal(role));
            }
        }

        return (false, null, null);
    }

    private static string GetRefusal(string role)
    {
        return RefusalMessages.TryGetValue(role, out var msg)
            ? msg
            : "I can only help with platform-related questions. Please consult a professional for other inquiries.";
    }
}
