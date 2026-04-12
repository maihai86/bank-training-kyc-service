using KycService.Domain.ValueObjects;

namespace KycService.Domain.Exceptions;

public sealed class DocumentAlreadySubmittedException(DocumentType documentType)
    : Exception($"Document of type '{documentType}' has already been submitted for this KYC case.");
