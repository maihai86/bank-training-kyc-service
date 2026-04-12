namespace KycService.Domain.Aggregates.AmlAlert;

public sealed record AmlAlertId(Guid Value)
{
    public static AmlAlertId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
