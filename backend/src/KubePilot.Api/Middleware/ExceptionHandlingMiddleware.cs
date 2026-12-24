using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using KubePilot.Domain.Exceptions;

namespace KubePilot.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ValidationException ex)
        {
            var errors = ex.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).Distinct().ToArray());

            var problem = new ValidationProblemDetails(errors)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred.",
                Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;

            await WriteProblemAsync(context, problem);
        }
        catch (NotFoundException ex)
        {
            await WriteProblemAsync(context, new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Resource not found",
                Detail = ex.Message,
                Instance = context.Request.Path
            });
        }
        catch (ConflictException ex)
        {
            await WriteProblemAsync(context, new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Resource conflict",
                Detail = ex.Message,
                Instance = context.Request.Path
            });
        }
        catch (ForbiddenNamespaceException ex)
        {
            await WriteProblemAsync(context, new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Namespace policy violation",
                Detail = ex.Message,
                Instance = context.Request.Path
            });
        }
        catch (KubernetesOperationException ex)
        {
            logger.LogError(ex, "Kubernetes operation failed for {Path}", context.Request.Path);
            await WriteProblemAsync(context, new ProblemDetails
            {
                Status = StatusCodes.Status502BadGateway,
                Title = "Kubernetes API error",
                Detail = ex.Message,
                Instance = context.Request.Path
            });
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Request aborted by client: {Path}", context.Request.Path);
            context.Response.StatusCode = 499;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteProblemAsync(context, new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
                Detail = "The server encountered an unexpected error. Check logs with the provided traceId.",
                Instance = context.Request.Path
            });
        }
    }

    private static async Task WriteProblemAsync(HttpContext context, ProblemDetails problem)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        problem.Extensions.TryAdd("traceId", context.TraceIdentifier);
        context.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem, problem.GetType(), new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }));
    }
}
