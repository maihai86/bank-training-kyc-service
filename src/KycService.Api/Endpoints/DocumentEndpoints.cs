using KycService.Application.Features.DocumentVerification.Commands;
using KycService.Domain.ValueObjects;
using MediatR;

namespace KycService.Api.Endpoints;

public static class DocumentEndpoints
{
    public static RouteGroupBuilder MapDocumentEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/{id:guid}/documents",
            async (Guid id, IFormFile file, string documentType, ISender sender, CancellationToken ct) =>
            {
                if (!Enum.TryParse<DocumentType>(documentType, ignoreCase: true, out var docType))
                    return Results.BadRequest($"Invalid document type '{documentType}'. Valid values: {string.Join(", ", Enum.GetNames<DocumentType>())}");

                await using var stream = file.OpenReadStream();
                var result = await sender.Send(new SubmitDocumentCommand(
                    KycCaseId: id,
                    DocumentType: docType,
                    FileStream: stream,
                    FileName: file.FileName,
                    ContentType: file.ContentType), ct);

                return Results.Ok(result);
            })
        .WithName("SubmitDocument")
        .WithSummary("Submit an identity document for OCR verification")
        .RequireAuthorization()
        .DisableAntiforgery()
        .Accepts<IFormFile>("multipart/form-data");

        return group;
    }
}
