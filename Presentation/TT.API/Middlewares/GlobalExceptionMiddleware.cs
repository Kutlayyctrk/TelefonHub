using System.Net;
using System.Security.Claims;
using System.Text.Json;
using TT.Domain.Constants;
using TT.Domain.Exceptions;

namespace TT.API.Middlewares
{
    public class GlobalExceptionMiddleware
    {
        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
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
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var (statusCode, clientMessage) = exception switch
            {
                SubscriptionLimitException => (HttpStatusCode.Forbidden, exception.Message),
                KeyNotFoundException => (HttpStatusCode.NotFound, "Kayýt bulunamadý."),
                UnauthorizedAccessException => (HttpStatusCode.Forbidden, "Bu iþleme yetkiniz yok."),
                InvalidOperationException => (HttpStatusCode.BadRequest, "Ýþlem gerçekleþtirilemedi."),
                _ => (HttpStatusCode.InternalServerError, "Beklenmeyen bir hata oluþtu.")
            };

            string userId = context.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anonymous";
            string tenantId = context.User?.FindFirstValue(ClaimConstants.TenantId) ?? "unknown";
            string requestPath = context.Request.Path;
            string requestMethod = context.Request.Method;

            if (statusCode == HttpStatusCode.InternalServerError)
            {
                _logger.LogError(exception,
                    "Unhandled exception | Method={RequestMethod} Path={RequestPath} UserId={UserId} TenantId={TenantId}",
                    requestMethod, requestPath, userId, tenantId);
            }
            else
            {
                _logger.LogWarning(
                    "Handled exception ({StatusCode}) | Method={RequestMethod} Path={RequestPath} UserId={UserId} TenantId={TenantId} ExceptionType={ExceptionType}",
                    (int)statusCode, requestMethod, requestPath, userId, tenantId, exception.GetType().Name);
            }

            context.Response.StatusCode = (int)statusCode;
            context.Response.ContentType = "application/json";

            var response = new
            {
                status = (int)statusCode,
                message = clientMessage
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
        }
    }
}
