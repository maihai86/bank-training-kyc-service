using NetArchTest.Rules;

namespace KycService.ArchitectureTests;

public sealed class LayerDependencyTests
{
    private const string DomainNamespace = "KycService.Domain";
    private const string ApplicationNamespace = "KycService.Application";
    private const string InfrastructureNamespace = "KycService.Infrastructure";
    private const string ApiNamespace = "KycService.Api";

    [Fact]
    public void Domain_ShouldNotDependOnApplication()
    {
        var result = Types.InAssembly(typeof(KycService.Domain.Common.AggregateRoot<>).Assembly)
            .ShouldNot()
            .HaveDependencyOn(ApplicationNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: $"Domain must not depend on Application. Failing types: {string.Join(", ", result.FailingTypes?.Select(t => t.FullName) ?? [])}");
    }

    [Fact]
    public void Domain_ShouldNotDependOnInfrastructure()
    {
        var result = Types.InAssembly(typeof(KycService.Domain.Common.AggregateRoot<>).Assembly)
            .ShouldNot()
            .HaveDependencyOn(InfrastructureNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: $"Domain must not depend on Infrastructure. Failing types: {string.Join(", ", result.FailingTypes?.Select(t => t.FullName) ?? [])}");
    }

    [Fact]
    public void Application_ShouldNotDependOnInfrastructure()
    {
        var result = Types.InAssembly(typeof(KycService.Application.Common.Interfaces.IKycRepository).Assembly)
            .ShouldNot()
            .HaveDependencyOn(InfrastructureNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: $"Application must not depend on Infrastructure. Failing types: {string.Join(", ", result.FailingTypes?.Select(t => t.FullName) ?? [])}");
    }

    [Fact]
    public void Application_ShouldNotDependOnApi()
    {
        var result = Types.InAssembly(typeof(KycService.Application.Common.Interfaces.IKycRepository).Assembly)
            .ShouldNot()
            .HaveDependencyOn(ApiNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: $"Application must not depend on Api. Failing types: {string.Join(", ", result.FailingTypes?.Select(t => t.FullName) ?? [])}");
    }

    [Fact]
    public void CommandHandlers_ShouldResideInApplicationFeatures()
    {
        var result = Types.InAssembly(typeof(KycService.Application.Common.Interfaces.IKycRepository).Assembly)
            .That()
            .HaveNameEndingWith("CommandHandler")
            .Should()
            .ResideInNamespaceStartingWith("KycService.Application.Features")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: $"CommandHandlers must reside in Application.Features. Failing types: {string.Join(", ", result.FailingTypes?.Select(t => t.FullName) ?? [])}");
    }

    [Fact]
    public void Repositories_ShouldResideInInfrastructurePersistence()
    {
        var result = Types.InAssembly(typeof(KycService.Infrastructure.Persistence.EfCore.KycDbContext).Assembly)
            .That()
            .HaveNameEndingWith("Repository")
            .Should()
            .ResideInNamespaceStartingWith("KycService.Infrastructure.Persistence")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            because: $"Repositories must reside in Infrastructure.Persistence. Failing types: {string.Join(", ", result.FailingTypes?.Select(t => t.FullName) ?? [])}");
    }
}
