using KycService.Domain.Common;

namespace KycService.Domain.ValueObjects;

public sealed record CountryCode
{
    public string Value { get; }

    private CountryCode(string value) => Value = value;

    public static Result<CountryCode> Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Result<CountryCode>.Failure("Country code cannot be empty.");

        var normalized = value.Trim().ToUpperInvariant();

        if (normalized.Length != 3)
            return Result<CountryCode>.Failure("Country code must be ISO 3166-1 alpha-3 (3 letters).");

        if (!normalized.All(char.IsLetter))
            return Result<CountryCode>.Failure("Country code must contain only letters.");

        return Result<CountryCode>.Success(new CountryCode(normalized));
    }

    public override string ToString() => Value;
}
