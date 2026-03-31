using System.Threading.Tasks;
using HRA.Domain.Entities;

namespace HRA.Application.Interfaces;

public interface IAutoApprovalEngine
{
    /// <summary>
    /// Processes a claim against its OCR results and the Employee's HRA plan rules.
    /// Mutates the claim status internally (e.g. Approved vs FlaggedForReview) before DB commit.
    /// Returns true if auto-approved, false otherwise.
    /// </summary>
    Task<bool> RunApprovalRulesAsync(Claim claim, OcrResult ocrResult, Employee employee);
}
