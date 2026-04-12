namespace KycService.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid UserId { get; }
    bool HasScope(string scope);
}
