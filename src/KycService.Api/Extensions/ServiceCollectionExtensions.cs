using Azure.AI.DocumentIntelligence;
using Azure.AI.Vision.Face;
using Azure.Storage.Blobs;
using KycService.Application.Common.Behaviors;
using KycService.Application.Common.Interfaces;
using KycService.Infrastructure.ExternalServices;
using KycService.Infrastructure.Messaging.Kafka.Consumers;
using KycService.Infrastructure.Messaging.Kafka.Publishers;
using KycService.Infrastructure.Persistence.Dapper;
using KycService.Infrastructure.Persistence.EfCore;
using KycService.Infrastructure.Persistence.EfCore.Repositories;
using KycService.Infrastructure.Storage;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace KycService.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddKycPersistence(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

        services.AddDbContext<KycDbContext>(opts =>
            opts.UseNpgsql(connectionString,
                npgsql => npgsql.MigrationsAssembly(typeof(KycDbContext).Assembly.GetName().Name)));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IKycRepository, EfKycRepository>();
        services.AddScoped<IAmlAlertRepository, EfAmlAlertRepository>();
        services.AddScoped<IDapperKycReadRepository>(sp =>
            new DapperKycReadRepository(connectionString));

        return services;
    }

    public static IServiceCollection AddKycAzureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var docIntelEndpoint = configuration["Azure:DocumentIntelligence:Endpoint"]
            ?? throw new InvalidOperationException("Azure:DocumentIntelligence:Endpoint is not configured.");
        var docIntelKey = configuration["Azure:DocumentIntelligence:ApiKey"]
            ?? throw new InvalidOperationException("Azure:DocumentIntelligence:ApiKey is not configured.");

        services.AddSingleton(_ => new DocumentIntelligenceClient(
            new Uri(docIntelEndpoint),
            new Azure.AzureKeyCredential(docIntelKey)));

        var faceEndpoint = configuration["Azure:Face:Endpoint"]
            ?? throw new InvalidOperationException("Azure:Face:Endpoint is not configured.");
        var faceKey = configuration["Azure:Face:ApiKey"]
            ?? throw new InvalidOperationException("Azure:Face:ApiKey is not configured.");

        services.AddSingleton(_ => new FaceSessionClient(
            new Uri(faceEndpoint),
            new Azure.AzureKeyCredential(faceKey)));

        var blobConnectionString = configuration["Azure:BlobStorage:ConnectionString"]
            ?? throw new InvalidOperationException("Azure:BlobStorage:ConnectionString is not configured.");

        services.AddSingleton(_ => new BlobServiceClient(blobConnectionString));
        services.Configure<BlobStorageOptions>(configuration.GetSection("Azure:BlobStorage"));
        services.AddScoped<IDocumentStorageService, AzureBlobDocumentStorage>();
        services.AddScoped<IDocumentOcrService, AzureDocumentIntelligenceService>();
        services.AddScoped<ILivenessService, AzureLivenessService>();

        return services;
    }

    public static IServiceCollection AddKycSanctionsAndRisk(this IServiceCollection services)
    {
        services.AddScoped<OfacSanctionsProvider>();
        services.AddScoped<UnSanctionsProvider>();
        services.AddScoped<ISanctionsProvider, OfacSanctionsProvider>();
        services.AddScoped<IRiskScoringService, CompositeRiskScoringService>();

        return services;
    }

    public static IServiceCollection AddKycMessaging(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var kafkaBootstraps = configuration["Kafka:Bootstraps"]
            ?? throw new InvalidOperationException("Kafka:Bootstraps is not configured.");

        services.AddMassTransit(cfg =>
        {
            cfg.UsingInMemory(); // Primary transport for in-process messaging

            cfg.AddRider(rider =>
            {
                rider.AddConsumer<UserRegisteredConsumer>();

                rider.AddProducer<KycApprovedIntegrationEvent>("kyc.approved");
                rider.AddProducer<KycRejectedIntegrationEvent>("kyc.rejected");
                rider.AddProducer<AmlAlertRaisedIntegrationEvent>("kyc.aml-alert-raised");

                rider.UsingKafka((ctx, kafka) =>
                {
                    kafka.Host(kafkaBootstraps);

                    kafka.TopicEndpoint<UserRegisteredIntegrationEvent>(
                        "iam.user-registered",
                        "kyc-service-group",
                        e =>
                        {
                            e.CreateIfMissing(t =>
                            {
                                t.NumPartitions = 1;
                                t.ReplicationFactor = 1;
                            });
                            e.ConfigureConsumer<UserRegisteredConsumer>(ctx);
                        });
                });
            });
        });

        services.AddScoped<IEventPublisher, KycEventPublisher>();

        return services;
    }

    public static IServiceCollection AddKycObservability(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOpenTelemetry()
            .WithTracing(tracing =>
            {
                tracing
                    .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService("kyc-service"))
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddOtlpExporter(otlp =>
                    {
                        otlp.Endpoint = new Uri(
                            configuration["OpenTelemetry:Endpoint"] ?? "http://localhost:4317");
                    });
            });

        return services;
    }
}
