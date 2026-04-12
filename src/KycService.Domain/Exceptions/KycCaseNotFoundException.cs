namespace KycService.Domain.Exceptions;

public sealed class KycCaseNotFoundException(Guid kycCaseId)
    : Exception($"KYC case with ID '{kycCaseId}' was not found.");
