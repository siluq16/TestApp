using Domain.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Net;

namespace WebApi.Middlewares
{
    public class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly ILogger<GlobalExceptionHandler> _logger;

        public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
        {
            _logger = logger;
        }

        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            HttpStatusCode statusCode;
            string title;

            if (exception is NotFoundException)
            {
                statusCode = HttpStatusCode.NotFound;
                title = "Resource Not Found";
            }
            else if (exception is ConflictException)
            {
                statusCode = HttpStatusCode.Conflict;
                title = "Conflict";
            }
            else if (exception is UnauthorizedException)
            {
                statusCode = HttpStatusCode.Unauthorized;
                title = "Unauthorized";
            }
            else if (exception is DomainException)
            {
                statusCode = HttpStatusCode.BadRequest;
                title = "Domain Validation Error";
            }
            else
            {
                statusCode = HttpStatusCode.InternalServerError;
                title = "Internal Server Error";
            }

            if (statusCode == HttpStatusCode.InternalServerError)
            {
                _logger.LogError(exception, "Unhandled exception occurred.");
            }
            else
            {
                _logger.LogWarning("Domain error ({StatusCode}): {Message}", (int)statusCode, exception.Message);
            }

            var problemDetails = new ProblemDetails
            {
                Status = (int)statusCode,
                Title = title,
                Detail = statusCode == HttpStatusCode.InternalServerError
                    ? "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau."
                    : exception.Message,
                Instance = httpContext.Request.Path
            };

            httpContext.Response.StatusCode = (int)statusCode;
            httpContext.Response.ContentType = "application/problem+json";
            await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

            return true;
        }
    }
}
