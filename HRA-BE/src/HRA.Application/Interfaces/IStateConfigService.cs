using HRA.Application.DTOs.Common;

namespace HRA.Application.Interfaces;

public interface IStateConfigService
{
    Task<StateConfigDto> GetActiveAsync(string stateCode, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StateConfigDto>> ListActiveAsync(CancellationToken cancellationToken = default);
}
