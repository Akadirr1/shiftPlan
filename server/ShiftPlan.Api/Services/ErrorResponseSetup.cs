using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using ShiftPlan.Api.Dtos;

namespace ShiftPlan.Api.Services;

public static class ErrorResponseSetup
{
    public static IMvcBuilder AddErrorResponses(this IMvcBuilder mvc)
    {
        mvc.Services.AddProblemDetails();
        mvc.Services.AddExceptionHandler<ApiExceptionHandler>();

        return mvc.ConfigureApiBehaviorOptions(options =>
        {
            options.SuppressMapClientErrors = true;
            options.InvalidModelStateResponseFactory = context =>
                new BadRequestObjectResult(new ErrorResponse("VALIDATION", "Girdi geçersiz.", CollectFieldErrors(context)));
        });
    }

    public static WebApplication UseErrorResponses(this WebApplication app)
    {
        app.UseExceptionHandler();
        app.UseStatusCodePages(async statusCodeContext =>
        {
            var response = statusCodeContext.HttpContext.Response;
            if (response.HasStarted || !string.IsNullOrEmpty(response.ContentType))
            {
                return;
            }

            await response.WriteAsJsonAsync(CreateStatusCodeError(response.StatusCode));
        });

        return app;
    }

    private static Dictionary<string, string> CollectFieldErrors(ActionContext context)
    {
        var hasBodyParseError = context.ModelState.Keys.Any(
            k => k.Length == 0 || k == "$" || k.StartsWith("$.", StringComparison.Ordinal));

        // Bozuk JSON'da gövde parametresinin kendisi de "zorunlu" hatası alır; bunu alan hatası saymıyoruz.
        var bodyParameterNames = hasBodyParseError
            ? context.ActionDescriptor.Parameters
                .Where(p => p.BindingInfo?.BindingSource == BindingSource.Body)
                .Select(p => p.Name)
                .ToHashSet(StringComparer.OrdinalIgnoreCase)
            : null;

        var fields = new Dictionary<string, string>();

        foreach (var (key, entry) in context.ModelState)
        {
            if (entry.Errors.Count == 0 || (bodyParameterNames is not null && bodyParameterNames.Contains(key)))
            {
                continue;
            }

            var fieldName = ToCamelCaseFieldName(key);
            if (fieldName is null)
            {
                continue;
            }

            var firstError = entry.Errors[0];
            var message = string.IsNullOrWhiteSpace(firstError.ErrorMessage)
                ? "Geçersiz değer."
                : firstError.ErrorMessage;

            fields.TryAdd(fieldName, message);
        }

        return fields;
    }

    private static string? ToCamelCaseFieldName(string key)
    {
        var trimmed = key.Trim();
        if (trimmed.StartsWith("$.", StringComparison.Ordinal))
        {
            trimmed = trimmed[2..];
        }
        else if (trimmed.StartsWith('$'))
        {
            trimmed = trimmed[1..];
        }

        if (trimmed.Length == 0)
        {
            return null;
        }

        var segments = trimmed.Split('.', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < segments.Length; i++)
        {
            segments[i] = JsonNamingPolicy.CamelCase.ConvertName(segments[i]);
        }

        return string.Join('.', segments);
    }

    private static ErrorResponse CreateStatusCodeError(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => new("VALIDATION", "Girdi geçersiz."),
        StatusCodes.Status401Unauthorized => new("UNAUTHORIZED", "Giriş yapılmamış veya oturumun süresi dolmuş."),
        StatusCodes.Status403Forbidden => new("FORBIDDEN", "Bu işlem için yetkin yok."),
        StatusCodes.Status404NotFound => new("NOT_FOUND", "Kayıt bulunamadı."),
        StatusCodes.Status405MethodNotAllowed => new("METHOD_NOT_ALLOWED", "Bu HTTP yöntemi desteklenmiyor."),
        StatusCodes.Status409Conflict => new("CONFLICT", "İşlem mevcut durumla çakışıyor."),
        StatusCodes.Status415UnsupportedMediaType => new("UNSUPPORTED_MEDIA_TYPE", "İstek içerik türü desteklenmiyor."),
        StatusCodes.Status429TooManyRequests => new("TOO_MANY_REQUESTS", "Çok fazla istek gönderildi."),
        >= 500 => new("INTERNAL", "Beklenmeyen bir hata oluştu."),
        _ => new("REQUEST_ERROR", "İstek işlenemedi.")
    };
}
