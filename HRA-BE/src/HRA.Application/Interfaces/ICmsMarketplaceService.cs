using HRA.Application.DTOs.Common;

namespace HRA.Application.Interfaces;

public interface ICmsMarketplaceService
{
    Task<List<CmsProviderSearchResponse>> AutocompleteProvidersAsync(CmsProviderSearchRequest request, CancellationToken ct = default);
    Task<List<CmsPlanResponse>> SearchPlansAsync(CmsPlanSearchRequest request, CancellationToken ct = default);
}
