namespace KycService.Domain.Aggregates.KycCase;

public sealed record KycCaseId(Guid Value)
{
    public static KycCaseId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
