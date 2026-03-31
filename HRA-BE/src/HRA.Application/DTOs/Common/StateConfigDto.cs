namespace HRA.Application.DTOs.Common;

public record StateConfigDto(
    string StateCode,
    string EobDisclosure,
    string SurpriseBillingNotice,
    string Version,
    DateTime EffectiveDate);
