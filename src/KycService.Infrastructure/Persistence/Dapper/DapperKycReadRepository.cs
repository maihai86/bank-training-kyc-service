using Dapper;
using Npgsql;

namespace KycService.Infrastructure.Persistence.Dapper;

public interface IDapperKycReadRepository
{
    Task<KycCaseSummaryDto?> GetSummaryByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<KycCaseSummaryDto>> GetByStatusAsync(string status, int limit = 50, CancellationToken cancellationToken = default);
}

public sealed record KycCaseSummaryDto(
    Guid Id,
    Guid UserId,
    string Status,
    string? RiskLevel,
    DateTimeOffset InitiatedAt,
    DateTimeOffset? ApprovedAt);

public sealed class DapperKycReadRepository(string connectionString) : IDapperKycReadRepository
{
    public async Task<KycCaseSummaryDto?> GetSummaryByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(connectionString);

        const string sql = """
            SELECT id, user_id, status, risk_level, initiated_at, approved_at
            FROM kyc_cases
            WHERE id = @id
            """;

        return await connection.QuerySingleOrDefaultAsync<KycCaseSummaryDto>(sql, new { id });
    }

    public async Task<IReadOnlyList<KycCaseSummaryDto>> GetByStatusAsync(
        string status,
        int limit = 50,
        CancellationToken cancellationToken = default)
    {
        await using var connection = new NpgsqlConnection(connectionString);

        const string sql = """
            SELECT id, user_id, status, risk_level, initiated_at, approved_at
            FROM kyc_cases
            WHERE status = @status
            ORDER BY initiated_at DESC
            LIMIT @limit
            """;

        var results = await connection.QueryAsync<KycCaseSummaryDto>(sql, new { status, limit });
        return results.ToList();
    }
}
