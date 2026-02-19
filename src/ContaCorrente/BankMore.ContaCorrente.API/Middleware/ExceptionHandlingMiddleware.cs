using BankMore.Shared.Core.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using System.Net;
using System.Text.Json;

namespace BankMore.ContaCorrente.API.Middleware;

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
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro não tratado: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var response = context.Response;
        response.ContentType = "application/json";

        ErrorResponse errorResponse;

        switch (exception)
        {
            case ValidationException validationEx:
                response.StatusCode = (int)HttpStatusCode.BadRequest;
                var errors = validationEx.Errors
                    .GroupBy(e => e.ErrorCode)
                    .Select(g => new { Code = g.Key, Message = g.First().ErrorMessage })
                    .ToList();

                errorResponse = new ErrorResponse
                {
                    ErrorCode = errors.FirstOrDefault()?.Code ?? ErrorCodes.INVALID_VALUE,
                    Message = string.Join("; ", errors.Select(e => e.Message)),
                    Details = errors
                };
                break;

            case DomainException domainEx:
                response.StatusCode = MapDomainExceptionToStatusCode(domainEx.ErrorCode);
                errorResponse = new ErrorResponse
                {
                    ErrorCode = domainEx.ErrorCode,
                    Message = domainEx.Message,
                    Details = domainEx.Details
                };
                break;

            case UnauthorizedAccessException:
                response.StatusCode = (int)HttpStatusCode.Unauthorized;
                errorResponse = new ErrorResponse
                {
                    ErrorCode = ErrorCodes.USER_UNAUTHORIZED,
                    Message = "Acesso não autorizado"
                };
                break;

            default:
                response.StatusCode = (int)HttpStatusCode.InternalServerError;
                errorResponse = new ErrorResponse
                {
                    ErrorCode = "INTERNAL_ERROR",
                    Message = "Erro interno do servidor"
                };
                break;
        }

        var result = JsonSerializer.Serialize(errorResponse, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await response.WriteAsync(result);
    }

    private static int MapDomainExceptionToStatusCode(string errorCode)
    {
        return errorCode switch
        {
            ErrorCodes.INVALID_DOCUMENT => (int)HttpStatusCode.BadRequest,
            ErrorCodes.INVALID_VALUE => (int)HttpStatusCode.BadRequest,
            ErrorCodes.INVALID_TYPE => (int)HttpStatusCode.BadRequest,
            ErrorCodes.INVALID_PASSWORD => (int)HttpStatusCode.BadRequest,
            ErrorCodes.INVALID_ACCOUNT => (int)HttpStatusCode.BadRequest,
            ErrorCodes.USER_UNAUTHORIZED => (int)HttpStatusCode.Unauthorized,
            ErrorCodes.TOKEN_EXPIRED => (int)HttpStatusCode.Unauthorized,
            ErrorCodes.TOKEN_INVALID => (int)HttpStatusCode.Unauthorized,
            ErrorCodes.INACTIVE_ACCOUNT => (int)HttpStatusCode.BadRequest,
            ErrorCodes.ACCOUNT_ALREADY_EXISTS => (int)HttpStatusCode.Conflict,
            ErrorCodes.DUPLICATE_REQUEST => (int)HttpStatusCode.Conflict,
            ErrorCodes.INSUFFICIENT_BALANCE => (int)HttpStatusCode.UnprocessableEntity,
            _ => (int)HttpStatusCode.InternalServerError
        };
    }
}
