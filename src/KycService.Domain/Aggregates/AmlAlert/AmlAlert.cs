using KycService.Domain.Common;

namespace KycService.Domain.Aggregates.AmlAlert;

public sealed class AmlAlert : AggregateRoot<AmlAlertId>
{
    public Guid KycCaseId { get; private set; }
    public Guid UserId { get; private set; }
    public AlertSeverity Severity { get; private set; }
    public AlertStatus Status { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public string? ResolutionNote { get; private set; }
    public DateTimeOffset RaisedAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }

    private AmlAlert() { } // EF Core

    public static AmlAlert Raise(
        AmlAlertId id,
        Guid kycCaseId,
        Guid userId,
        AlertSeverity severity,
        string description)
    {
        return new AmlAlert
        {
            Id = id,
            KycCaseId = kycCaseId,
            UserId = userId,
            Severity = severity,
            Status = AlertStatus.Open,
            Description = description,
            RaisedAt = DateTimeOffset.UtcNow
        };
    }

    public Result Resolve(string resolutionNote)
    {
        if (Status == AlertStatus.Resolved || Status == AlertStatus.FalsePositive)
            return Result.Failure($"Alert is already in terminal state '{Status}'.");

        Status = AlertStatus.Resolved;
        ResolutionNote = resolutionNote;
        ResolvedAt = DateTimeOffset.UtcNow;
        return Result.Success();
    }

    public Result MarkAsFalsePositive(string note)
    {
        if (Status == AlertStatus.Resolved || Status == AlertStatus.FalsePositive)
            return Result.Failure($"Alert is already in terminal state '{Status}'.");

        Status = AlertStatus.FalsePositive;
        ResolutionNote = note;
        ResolvedAt = DateTimeOffset.UtcNow;
        return Result.Success();
    }

    public Result StartReview()
    {
        if (Status != AlertStatus.Open)
            return Result.Failure("Only open alerts can be placed under review.");

        Status = AlertStatus.UnderReview;
        return Result.Success();
    }
}
