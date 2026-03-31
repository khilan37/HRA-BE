using HRA.Domain.Enums;

namespace HRA.Application.DTOs.Employer;

public class InviteEmployeeRequest
{
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeWorkEmail { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public EmploymentType EmploymentType { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public string HraPlanTier { get; set; } = string.Empty;
}

public class InvitationListItemResponse
{
    public Guid Id { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EmployeeEmail { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public EmploymentType EmploymentType { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public string HraPlanTier { get; set; } = string.Empty;
    public InvitationStatus Status { get; set; }
    public DateTime SentAt { get; set; }
    public DateTime TokenExpiresAt { get; set; }
    public int DaysUntilExpiry { get; set; }
    public DateTime? AcceptedAt { get; set; }
    public DateTime? ResentAt { get; set; }
    public int ResentCount { get; set; }
}

public class EmployerEmployeeListItemResponse
{
    public Guid? EmployeeId { get; set; }
    public Guid InvitationId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string EmailAddress { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public EmploymentType EmploymentType { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public InvitationStatus InvitationStatus { get; set; }
    public EmployeeAccountStatus? AccountStatus { get; set; }
    public decimal HraBalance { get; set; }
    public int ClaimsCount { get; set; }
    public DateTime DateInvited { get; set; }
    public DateTime? StartDate { get; set; }
}

public class EmployerEmployeeListResponse
{
    public int TotalEmployeesInvited { get; set; }
    public int ActiveEmployees { get; set; }
    public int PendingInvitations { get; set; }
    public int ExpiredInvitations { get; set; }
    public List<EmployerEmployeeListItemResponse> Employees { get; set; } = new();
}

public class EmployerEmployeeDetailResponse
{
    public Guid EmployeeId { get; set; }
    public Guid? InvitationId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string WorkEmail { get; set; } = string.Empty;
    public string PersonalEmail { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public EmploymentType EmploymentType { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public DateTime? WorkStartDate { get; set; }
    public EmployeeAccountStatus Status { get; set; }
    public decimal HraBalance { get; set; }
    public int ClaimsCount { get; set; }
    public DateTime? OnboardedAt { get; set; }
    public DateTime DateInvited { get; set; }
    public InvitationStatus InvitationStatus { get; set; }
}

public class UpdateEmployerEmployeeRequest
{
    public string Department { get; set; } = string.Empty;
    public EmploymentType EmploymentType { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public DateTime? WorkStartDate { get; set; }
    public string HraPlanTier { get; set; } = string.Empty;
}
