namespace KycService.Domain.Aggregates.AmlAlert;

public enum AlertStatus
{
    Open = 1,
    UnderReview = 2,
    Resolved = 3,
    FalsePositive = 4
}
