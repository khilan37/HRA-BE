namespace HRA.Application.DTOs.Common;

public class CmsProviderSearchRequest
{
    public string Query { get; set; } = string.Empty;
    public string ZipCode { get; set; } = string.Empty;
    public int Limit { get; set; } = 10;
}

public class CmsProviderSearchResponse
{
    public string Npi { get; set; } = string.Empty;
    public string ProviderName { get; set; } = string.Empty;
    public string Specialty { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
}

public class CmsPlanSearchRequest
{
    public string ZipCode { get; set; } = string.Empty;
    public int HouseholdSize { get; set; } = 1;
    public decimal HouseholdIncome { get; set; } = 0;
    public int Age { get; set; } = 30;
    public string Gender { get; set; } = "Female";
}

public class CmsPlanResponse
{
    public string PlanId { get; set; } = string.Empty;
    public string CarrierName { get; set; } = string.Empty;
    public string PlanName { get; set; } = string.Empty;
    public string MetalLevel { get; set; } = string.Empty;
    public decimal Premium { get; set; }
    public decimal Deductible { get; set; }
    public decimal OutOfPocketMax { get; set; }
}
