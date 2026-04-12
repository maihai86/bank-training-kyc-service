using FluentValidation;
using KycService.Domain.Exceptions;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace KycService.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception | Path: {Path}", context.Request.Path);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title, detail) = exception switch
        {
            ValidationException ve => (
                HttpStatusCode.BadRequest,
                "Validation failed",
                string.Join("; ", ve.Errors.Select(e => e.ErrorMessage))),

            KycCaseNotFoundException => (
                HttpStatusCode.NotFound,
                "KYC case not found",
                exception.Message),

            DocumentAlreadySubmittedException => (
                HttpStatusCode.Conflict,
                "Document already submitted",
                exception.Message),

            LivenessSessionExpiredException => (
                HttpStatusCode.Gone,
                "Liveness session expired",
                exception.Message),

            UnauthorizedAccessException => (
                HttpStatusCode.Forbidden,
                "Forbidden",
                exception.Message),

            InvalidOperationException => (
                HttpStatusCode.UnprocessableEntity,
                "Business rule violation",
                exception.Message),

            _ => (
                HttpStatusCode.InternalServerError,
                "An unexpected error occurred",
                "Please try again later or contact support.")
        };

        var problem = new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path
        };

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/problem+json";

        return context.Response.WriteAsJsonAsync(problem);
    }
}
