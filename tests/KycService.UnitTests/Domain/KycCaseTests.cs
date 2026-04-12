using KycService.Domain.Aggregates.KycCase;
using KycService.Domain.Aggregates.KycCase.DomainEvents;
using KycService.Domain.ValueObjects;

namespace KycService.UnitTests.Domain;

public sealed class KycCaseTests
{
    private static KycCase CreateInitiatedCase()
    {
        var id = KycCaseId.New();
        return KycCase.Initiate(id, Guid.NewGuid());
    }

    private static KycDocument CreateAuthenticDocument(DocumentType type = DocumentType.NationalId) =>
        new(
            Id: Guid.NewGuid(),
            DocumentType: type,
            FileRef: "test/doc.jpg",
            ExtractedName: "John Doe",
            ExtractedDob: new DateOnly(1990, 1, 1),
            ExtractedIdNumber: "ID123456",
            ExtractedNationality: "USA",
            OcrConfidence: 0.95m,
            IsAuthentic: true,
            SubmittedAt: DateTimeOffset.UtcNow);

    [Fact]
    public void Initiate_ShouldSetStatusToInitiated()
    {
        var kycCase = CreateInitiatedCase();

        kycCase.Status.Should().Be(KycStatus.Initiated);
    }

    [Fact]
    public void Initiate_ShouldRaiseKycCaseInitiatedEvent()
    {
        var kycCase = CreateInitiatedCase();

        kycCase.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<KycCaseInitiatedDomainEvent>();
    }

    [Fact]
    public void AddDocument_WithAuthenticDocument_ShouldAdvanceStatusToDocumentSubmitted()
    {
        var kycCase = CreateInitiatedCase();
        var doc = CreateAuthenticDocument();

        var result = kycCase.AddDocument(doc);

        result.IsSuccess.Should().BeTrue();
        kycCase.Status.Should().Be(KycStatus.DocumentSubmitted);
    }

    [Fact]
    public void AddDocument_WithAuthenticDocument_ShouldRaiseDocumentVerifiedEvent()
    {
        var kycCase = CreateInitiatedCase();
        kycCase.ClearDomainEvents();

        var result = kycCase.AddDocument(CreateAuthenticDocument());

        result.IsSuccess.Should().BeTrue();
        kycCase.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<DocumentVerifiedDomainEvent>();
    }

    [Fact]
    public void AddDocument_WithDuplicateType_ShouldReturnFailure()
    {
        var kycCase = CreateInitiatedCase();
        kycCase.AddDocument(CreateAuthenticDocument(DocumentType.NationalId));
        kycCase.ClearDomainEvents();

        var result = kycCase.AddDocument(CreateAuthenticDocument(DocumentType.NationalId));

        result.IsFailure.Should().BeTrue();
        result.Error.Should().Contain("already submitted");
    }

    [Fact]
    public void RecordLivenessResult_WithPassingScore_ShouldAdvanceStatusToLivenessPassed()
    {
        var kycCase = CreateInitiatedCase();
        kycCase.AddDocument(CreateAuthenticDocument());
        kycCase.ClearDomainEvents();

        var livenessCheck = new LivenessCheck("session-1", 0.95m, true, DateTimeOffset.UtcNow);
        var result = kycCase.RecordLivenessResult(livenessCheck);

        result.IsSuccess.Should().BeTrue();
        kycCase.Status.Should().Be(KycStatus.LivenessPassed);
    }

    [Fact]
    public void RecordLivenessResult_WithPassingScore_ShouldRaiseLivenessPassedEvent()
    {
        var kycCase = CreateInitiatedCase();
        kycCase.AddDocument(CreateAuthenticDocument());
        kycCase.ClearDomainEvents();

        var livenessCheck = new LivenessCheck("session-1", 0.95m, true, DateTimeOffset.UtcNow);
        kycCase.RecordLivenessResult(livenessCheck);

        kycCase.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<LivenessPassedDomainEvent>();
    }

    [Fact]
    public void RecordLivenessResult_WithFailingScore_ShouldSetStatusToRejected()
    {
        var kycCase = CreateInitiatedCase();
        kycCase.AddDocument(CreateAuthenticDocument());
        kycCase.ClearDomainEvents();

        var livenessCheck = new LivenessCheck("session-1", 0.50m, false, DateTimeOffset.UtcNow);
        var result = kycCase.RecordLivenessResult(livenessCheck);

        result.IsSuccess.Should().BeTrue();
        kycCase.Status.Should().Be(KycStatus.Rejected);
    }

    [Fact]
    public void RecordLivenessResult_BeforeDocumentSubmission_ShouldReturnFailure()
    {
        var kycCase = CreateInitiatedCase();

        var livenessCheck = new LivenessCheck("session-1", 0.95m, true, DateTimeOffset.UtcNow);
        var result = kycCase.RecordLivenessResult(livenessCheck);

        result.IsFailure.Should().BeTrue();
    }

    [Fact]
    public void RecordSanctionsResult_WithNoMatch_ShouldAdvanceStatusToSanctionsClear()
    {
        var kycCase = CreateInitiatedCase();
        kycCase.AddDocument(CreateAuthenticDocument());
        kycCase.RecordLivenessResult(new LivenessCheck("session-1", 0.95m, true, DateTimeOffset.UtcNow));
        kycCase.ClearDomainEvents();

        var result = kycCase.RecordSanctionsResult(SanctionsResult.Clear());

        result.IsSuccess.Should().BeTrue();
        kycCase.Status.Should().Be(KycStatus.SanctionsClear);
    }

    [Fact]
    public void RecordSanctionsResult_WithMatch_ShouldSetStatusToRejected()
    {
        var kycCase = CreateInitiatedCase();
        kycCase.AddDocument(CreateAuthenticDocument());
        kycCase.RecordLivenessResult(new LivenessCheck("session-1", 0.95m, true, DateTimeOffset.UtcNow));
        kycCase.ClearDomainEvents();

        var result = kycCase.RecordSanctionsResult(
            SanctionsResult.Match(SanctionsList.Ofac, "John Doe", 0.92m));

        result.IsSuccess.Should().BeTrue();
        kycCase.Status.Should().Be(KycStatus.Rejected);
    }

    [Fact]
    public void Approve_WithLowRisk_ShouldSetStatusToApproved()
    {
        var kycCase = CreateInitiatedCase();
        kycCase.AddDocument(CreateAuthenticDocument());
        kycCase.RecordLivenessResult(new LivenessCheck("session-1", 0.95m, true, DateTimeOffset.UtcNow));
        kycCase.RecordSanctionsResult(SanctionsResult.Clear());
        kycCase.ClearDomainEvents();

        var result = kycCase.Approve(RiskLevel.Low);

        result.IsSuccess.Should().BeTrue();
        kycCase.Status.Should().Be(KycStatus.Approved);
        kycCase.RiskLevel.Should().Be(RiskLevel.Low);
        kycCase.ApprovedAt.Should().NotBeNull();
    }

    [Fact]
    public void Approve_WithHighRisk_ShouldRouteToEddRequired()
    {
        var kycCase = CreateInitiatedCase();
        kycCase.AddDocument(CreateAuthenticDocument());
        kycCase.RecordLivenessResult(new LivenessCheck("session-1", 0.95m, true, DateTimeOffset.UtcNow));
        kycCase.RecordSanctionsResult(SanctionsResult.Clear());
        kycCase.ClearDomainEvents();

        var result = kycCase.Approve(RiskLevel.High);

        result.IsSuccess.Should().BeTrue();
        kycCase.Status.Should().Be(KycStatus.EddRequired);
        kycCase.DomainEvents.Should().ContainSingle()
            .Which.Should().BeOfType<EddRequestedDomainEvent>();
    }

    [Fact]
    public void Approve_WithPepRisk_ShouldRouteToEddRequired()
    {
        var kycCase = CreateInitiatedCase();
        kycCase.AddDocument(CreateAuthenticDocument());
        kycCase.RecordLivenessResult(new LivenessCheck("session-1", 0.95m, true, DateTimeOffset.UtcNow));
        kycCase.RecordSanctionsResult(SanctionsResult.Clear());
        kycCase.ClearDomainEvents();

        var result = kycCase.Approve(RiskLevel.Pep);

        result.IsSuccess.Should().BeTrue();
        kycCase.Status.Should().Be(KycStatus.EddRequired);
    }

    [Fact]
    public void Approve_WithHighRisk_ShouldApproveWhenAlreadyEddRequired()
    {
        var kycCase = CreateInitiatedCase();
        kycCase.AddDocument(CreateAuthenticDocument());
        kycCase.RecordLivenessResult(new LivenessCheck("session-1", 0.95m, true, DateTimeOffset.UtcNow));
        kycCase.RecordSanctionsResult(SanctionsResult.Clear());
        kycCase.Approve(RiskLevel.High); // Routes to EDD
        kycCase.ClearDomainEvents();

        // Manual review completed — now actually approve
        var result = kycCase.Approve(RiskLevel.High);

        result.IsSuccess.Should().BeTrue();
        kycCase.Status.Should().Be(KycStatus.Approved);
    }
}
