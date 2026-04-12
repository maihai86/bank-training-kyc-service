using KycService.Application.Common.Behaviors;
using KycService.Application.Common.Interfaces;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace KycService.UnitTests.Application;

public sealed class ComplianceCheckBehaviorTests
{
    private readonly ICurrentUserService _currentUser = Substitute.For<ICurrentUserService>();
    private readonly ComplianceCheckBehavior<TestKycCommand, TestResponse> _behavior;
    private bool _nextCalled;

    public ComplianceCheckBehaviorTests()
    {
        _behavior = new ComplianceCheckBehavior<TestKycCommand, TestResponse>(
            _currentUser,
            NullLogger<ComplianceCheckBehavior<TestKycCommand, TestResponse>>.Instance);
        _nextCalled = false;
    }

    [Fact]
    public async Task Handle_WithValidScope_ShouldCallNext()
    {
        _currentUser.HasScope("kyc:write").Returns(true);
        _currentUser.UserId.Returns(Guid.NewGuid());

        var command = new TestKycCommand(Guid.NewGuid());

        await _behavior.Handle(command, Next, CancellationToken.None);

        _nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithoutRequiredScope_ShouldThrow()
    {
        _currentUser.HasScope("kyc:write").Returns(false);
        _currentUser.UserId.Returns(Guid.NewGuid());

        var command = new TestKycCommand(Guid.NewGuid());

        var act = async () => await _behavior.Handle(command, Next, CancellationToken.None);

        await act.Should().ThrowAsync<UnauthorizedAccessException>()
            .WithMessage("*kyc:write*");
    }

    [Fact]
    public async Task Handle_NonKycCommand_ShouldCallNextWithoutScopeCheck()
    {
        var nonKycBehavior = new ComplianceCheckBehavior<NonKycCommand, TestResponse>(
            _currentUser,
            NullLogger<ComplianceCheckBehavior<NonKycCommand, TestResponse>>.Instance);

        var command = new NonKycCommand();
        var nonKycNextCalled = false;
        Task<TestResponse> NonKycNext() { nonKycNextCalled = true; return Task.FromResult(new TestResponse()); }

        await nonKycBehavior.Handle(command, NonKycNext, CancellationToken.None);

        nonKycNextCalled.Should().BeTrue();
        _currentUser.DidNotReceive().HasScope(Arg.Any<string>());
    }

    private Task<TestResponse> Next()
    {
        _nextCalled = true;
        return Task.FromResult(new TestResponse());
    }
}

public sealed record TestKycCommand(Guid KycCaseId) : IRequest<TestResponse>, IKycCaseCommand;

public sealed record NonKycCommand : IRequest<TestResponse>;

public sealed record TestResponse;
