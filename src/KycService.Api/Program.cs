using KycService.Infrastructure.Persistence.EfCore;
using Microsoft.EntityFrameworkCore;
using FluentValidation;
using KycService.Api.Endpoints;
using KycService.Api.Extensions;
using KycService.Api.Middleware;
using KycService.Application.Common.Behaviors;
using KycService.Application.Common.Interfaces;
using KycService.Infrastructure;
using MediatR;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Logging
builder.Host.UseSerilog((ctx, cfg) =>
    cfg.ReadFrom.Configuration(ctx.Configuration)
       .Enrich.FromLogContext()
       .Enrich.WithMachineName()
       .WriteTo.Console());

// MediatR
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(
        typeof(KycService.Application.Features.KycCase.Commands.InitiateKycCaseCommand).Assembly);
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(AuditLoggingBehavior<,>));
    cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ComplianceCheckBehavior<,>));
});

// Validators
builder.Services.AddValidatorsFromAssembly(
    typeof(KycService.Application.Features.DocumentVerification.Commands.SubmitDocumentCommandValidator).Assembly);

// Infrastructure
builder.Services.AddKycPersistence(builder.Configuration);
builder.Services.AddKycAzureServices(builder.Configuration);
builder.Services.AddKycSanctionsAndRisk();
builder.Services.AddKycMessaging(builder.Configuration);
builder.Services.AddKycObservability(builder.Configuration);

// Current user
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

// Authentication / Authorization
builder.Services.AddAuthentication("Bearer")
    .AddJwtBearer("Bearer", opts =>
    {
        opts.Authority = builder.Configuration["Keycloak:Authority"]
            ?? throw new InvalidOperationException("Keycloak:Authority is not configured.");
        opts.Audience = builder.Configuration["Keycloak:ClientId"] ?? "kyc-service";
        opts.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    });

builder.Services.AddAuthorization(opts =>
{
    opts.AddPolicy("kyc:read", p => p.RequireClaim("scope", "kyc:read"));
    opts.AddPolicy("kyc:write", p => p.RequireClaim("scope", "kyc:write"));
});

// OpenAPI
builder.Services.AddOpenApi();

// Health checks
builder.Services.AddHealthChecks()
    .AddNpgSql(
        builder.Configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured."),
        name: "postgres",
        tags: ["ready"]);

var app = builder.Build();

// Job migration lúc deploy: chạy migration rồi thoát, không mở cổng, không nối Kafka.
if (args.Contains("--migrate"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<KycDbContext>().Database.MigrateAsync();
    return;
}

// Middleware pipeline
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.UseAuthentication();
app.UseAuthorization();

// Endpoints
var kycGroup = app.MapGroup("/api/v1/kyc");

kycGroup.MapGroup("/cases")
    .MapKycCaseEndpoints()
    .MapDocumentEndpoints()
    .MapLivenessEndpoints()
    .MapSanctionsEndpoints();

kycGroup.MapGroup("/alerts")
    .MapAlertEndpoints();

app.MapDevToolsEndpoints();

// Health endpoints
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = h => h.Tags.Contains("ready") });

app.Run();

// Required for WebApplicationFactory in integration tests
public partial class Program;
