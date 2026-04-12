namespace KycService.Domain.Aggregates.KycCase;

public enum KycStatus
{
    Initiated = 1,
    DocumentSubmitted = 2,
    LivenessPassed = 3,
    SanctionsClear = 4,
    EddRequired = 5,
    Approved = 6,
    Rejected = 7
}
