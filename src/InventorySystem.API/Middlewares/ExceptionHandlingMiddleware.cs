using InventorySystem.Application.Common.Excel;
using FluentValidation;
using InventorySystem.Application.Common.Localization;
using Microsoft.AspNetCore.Localization;
using System.Net;
using System.Text.Json;

namespace InventorySystem.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ExcelHeaderException ex){
            var language = GetLanguage(context);
            var message = ex.Missing.Length == 0 ? LocalizationService.Get(ex.Message, language) : string.Format(LocalizationService.Get(LocalizationKeys.Excel.MissingColumns, language), string.Join(", ", ex.Missing.Select(c => LocalizationService.Get("Excel." + c, language))));
            if (ex.FileRole != null) message = LocalizationService.Get(ex.FileRole, language) + ": " + message;
            await WriteResponse(context, HttpStatusCode.BadRequest, message);
        }
        catch (ValidationException ex)
        {
            await HandleValidationException(
                context,
                ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            await HandleUnauthorizedException(
                context,
                ex);
        }
        catch (KeyNotFoundException ex)
        {
            await HandleNotFoundException(
                context,
                ex);
        }
        catch (InvalidOperationException ex) when (ArabicResources.Values.ContainsKey(ex.Message) && EnglishResources.Values.ContainsKey(ex.Message))
        {
            await WriteResponse(context, HttpStatusCode.BadRequest, LocalizationService.Get(ex.Message, GetLanguage(context)), errorCode: ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception. Path: {Path}; TraceId: {TraceId}", context.Request.Path, context.TraceIdentifier);
            await HandleException(
                context,
                ex);
        }
    }

    private static async Task HandleValidationException(
        HttpContext context,
        ValidationException ex)
    {
        var language = GetLanguage(context);

        var errors = ex.Errors
            .GroupBy(e => e.PropertyName)
            .ToDictionary(
                g => LocalizationService.Get(g.Key, language),
                g => g.Select(e =>
                    LocalizationService.Get(
                        e.ErrorMessage,
                        language))
                    .ToArray());

        await WriteResponse(
            context,
            HttpStatusCode.BadRequest,
            LocalizationService.Get(
                LocalizationKeys.Common.ValidationFailed,
                language),
            errors);
    }

    private static async Task HandleUnauthorizedException(
        HttpContext context,
        UnauthorizedAccessException ex)
    {
        var language = GetLanguage(context);

        await WriteResponse(
            context,
            HttpStatusCode.Forbidden,
            ex.Message,
            null);
    }

    private static async Task HandleNotFoundException(
        HttpContext context,
        KeyNotFoundException ex)
    {
        var language = GetLanguage(context);

        await WriteResponse(
            context,
            HttpStatusCode.NotFound,
            ex.Message,
            null);
    }

    private static async Task HandleException(HttpContext context, Exception ex){
        var language = GetLanguage(context);

        var message = LocalizationService.Get(
            LocalizationKeys.Common.OperationFailed,
            language);

        await WriteResponse(
            context,
            HttpStatusCode.InternalServerError,
            message);
    }
    private static string GetLanguage(
        HttpContext context)
    {
        return context.Features
            .Get<IRequestCultureFeature>()?
            .RequestCulture
            .UICulture
            .TwoLetterISOLanguageName
            .ToLowerInvariant()
            ?? "ar";
    }

    private static async Task WriteResponse(
        HttpContext context,
        HttpStatusCode statusCode,
        string message,
        object? errors = null, string? errorCode = null)
    {
        context.Response.StatusCode =
            (int)statusCode;

        context.Response.ContentType =
            "application/json";

        var response = new
        {
            statusCode = (int)statusCode,
            message,
            errors,
            errorCode = errorCode ?? statusCode.ToString(),
            traceId = context.TraceIdentifier
        };

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(response));
    }
}
