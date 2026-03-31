namespace HRA.Domain.Enums;

/// <summary>
/// IRS §213(d) qualified medical expense categories
/// </summary>
public enum ExpenseCategory
{
    DoctorVisit = 1,
    Prescription = 2,
    DentalCare = 3,
    VisionCare = 4,
    MentalHealth = 5,
    HospitalServices = 6,
    LabTests = 7,
    PhysicalTherapy = 8,
    MedicalEquipment = 9,
    Preventive = 10,
    EmergencyServices = 11,
    Specialist = 12,
    OtherQualified = 99
}
