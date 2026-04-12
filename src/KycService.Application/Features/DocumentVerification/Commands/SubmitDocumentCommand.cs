using FluentValidation;
using KycService.Application.Common.Behaviors;
using KycService.Application.Common.Interfaces;
using KycService.Domain.Aggregates.KycCase;
using KycService.Domain.Exceptions;
using KycService.Domain.ValueObjects;
using MediatR;

namespace KycService.Application.Features.DocumentVerification.Commands;

public sealed record SubmitDocumentCommand(
    Guid KycCaseId,
    DocumentType DocumentType,
    Stream FileStream,
    string FileName,
    string ContentType) : IRequest<SubmitDocumentResponse>, IKycCaseCommand;

public sealed record SubmitDocumentResponse(
    Guid DocumentId,
    string ExtractedName,
    DateOnly ExtractedDob,
    string ExtractedIdNumber,
    decimal OcrConfidence,
    bool IsAuthentic);

public sealed class SubmitDocumentCommandValidator : AbstractValidator<SubmitDocumentCommand>
{
    public SubmitDocumentCommandValidator()
    {
        RuleFor(x => x.KycCaseId).NotEmpty();
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(255);
        RuleFor(x => x.ContentType)
            .NotEmpty()
            .Must(ct => ct is "image/jpeg" or "image/png" or "application/pdf")
            .WithMessage("Supported content types: image/jpeg, image/png, application/pdf");
        RuleFor(x => x.FileStream)
            .NotNull()
            .Must(s => s.Length > 0)
            .WithMessage("File stream must not be empty.")
            .Must(s => s.Length <= 10 * 1024 * 1024)
            .WithMessage("File must not exceed 10 MB.");
    }
}

public sealed class SubmitDocumentCommandHandler(
    IKycRepository kycRepository,
    IDocumentStorageService documentStorage,
    IDocumentOcrService ocrService,
    IUnitOfWork unitOfWork,
    IEventPublisher eventPublisher)
    : IRequestHandler<SubmitDocumentCommand, SubmitDocumentResponse>
{
    public async Task<SubmitDocumentResponse> Handle(
        SubmitDocumentCommand request,
        CancellationToken cancellationToken)
    {
        var kycCase = await kycRepository.GetByIdAsync(
            new KycCaseId(request.KycCaseId), cancellationToken)
            ?? throw new KycCaseNotFoundException(request.KycCaseId);

        var fileRef = await documentStorage.UploadAsync(
            kycCase.UserId.ToString(),
            request.FileName,
            request.FileStream,
            request.ContentType,
            cancellationToken);

        var ocrResult = await ocrService.ExtractDocumentDataAsync(
            request.FileStream,
            request.DocumentType,
            cancellationToken);

        var documentId = Guid.NewGuid();
        var document = new KycDocument(
            Id: documentId,
            DocumentType: request.DocumentType,
            FileRef: fileRef,
            ExtractedName: ocrResult.Name,
            ExtractedDob: ocrResult.DateOfBirth,
            ExtractedIdNumber: ocrResult.IdNumber,
            ExtractedNationality: ocrResult.Nationality,
            OcrConfidence: ocrResult.Confidence,
            IsAuthentic: ocrResult.IsAuthentic,
            SubmittedAt: DateTimeOffset.UtcNow);

        var result = kycCase.AddDocument(document);
        if (result.IsFailure)
            throw new InvalidOperationException(result.Error);

        foreach (var domainEvent in kycCase.DomainEvents)
            await eventPublisher.PublishAsync(domainEvent, cancellationToken);

        kycCase.ClearDomainEvents();

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new SubmitDocumentResponse(
            DocumentId: documentId,
            ExtractedName: ocrResult.Name,
            ExtractedDob: ocrResult.DateOfBirth,
            ExtractedIdNumber: ocrResult.IdNumber,
            OcrConfidence: ocrResult.Confidence,
            IsAuthentic: ocrResult.IsAuthentic);
    }
}
