using HRA.Application.DTOs.Common;
using HRA.Application.Interfaces;
using HRA.Domain.Entities;
using HRA.Domain.Interfaces;

namespace HRA.Infrastructure.Services;

/// <summary>
/// Provides state-specific disclosures and EOB text. Uses DB if present, otherwise falls back to in-memory defaults.
/// </summary>
public class StateConfigService : IStateConfigService
{
    private readonly IRepository<StateConfig> _stateRepo;

    private static readonly Dictionary<string, StateConfigDto> Defaults = new(StringComparer.OrdinalIgnoreCase)
    {
        ["TX"] = new("TX", "Texas surprise billing notice goes here.", "Federal No Surprises Act applies.", "v1", DateTime.UtcNow),
        ["FL"] = new("FL", "Florida disclosure text.", "Federal No Surprises Act applies.", "v1", DateTime.UtcNow),
        ["GA"] = new("GA", "Georgia disclosure text.", "Federal No Surprises Act applies.", "v1", DateTime.UtcNow),
        ["AZ"] = new("AZ", "Arizona disclosure text.", "Federal No Surprises Act applies.", "v1", DateTime.UtcNow)
    };

    public StateConfigService(IRepository<StateConfig> stateRepo)
    {
        _stateRepo = stateRepo;
    }

    public async Task<StateConfigDto> GetActiveAsync(string stateCode, CancellationToken cancellationToken = default)
    {
        var matches = await _stateRepo.FindAsync(s => s.StateCode == stateCode && s.IsActive, cancellationToken);
        var cfg = matches.OrderByDescending(s => s.EffectiveDate).FirstOrDefault();
        if (cfg != null)
        {
            return new StateConfigDto(cfg.StateCode, cfg.EobDisclosure, cfg.SurpriseBillingNotice, cfg.Version, cfg.EffectiveDate);
        }

        if (Defaults.TryGetValue(stateCode, out var def))
            return def;

        throw new InvalidOperationException($"No state config found for {stateCode}");
    }

    public async Task<IReadOnlyList<StateConfigDto>> ListActiveAsync(CancellationToken cancellationToken = default)
    {
        var active = await _stateRepo.FindAsync(s => s.IsActive, cancellationToken);
        if (active.Count == 0)
            return Defaults.Values.ToList();

        return active.Select(s => new StateConfigDto(s.StateCode, s.EobDisclosure, s.SurpriseBillingNotice, s.Version, s.EffectiveDate)).ToList();
    }
}
