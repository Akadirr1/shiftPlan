using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Services;

namespace ShiftPlan.Tests;

public sealed class ErrorHandlingTests : IClassFixture<ErrorHandlingWebApplicationFactory>
{
    private readonly HttpClient client;

    public ErrorHandlingTests(ErrorHandlingWebApplicationFactory factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task ApiException_ReturnsStatusCodeAndFullErrorBodyWithEmptyFields()
    {
        var response = await client.GetAsync("/api/test-errors/api-exception");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        var root = document.RootElement;

        Assert.Equal("REQUIREMENT_FULL", root.GetProperty("code").GetString());
        Assert.Equal("Bu görev için gerekli personel sayısı doldu.", root.GetProperty("message").GetString());

        var fields = root.GetProperty("fields");
        Assert.Equal(JsonValueKind.Object, fields.ValueKind);
        Assert.Empty(fields.EnumerateObject());

        var reasons = root.GetProperty("reasons");
        Assert.Equal(JsonValueKind.Array, reasons.ValueKind);
        var reason = Assert.Single(reasons.EnumerateArray());
        Assert.Equal("OVERLAP", reason.GetProperty("code").GetString());
        Assert.Equal("21.12 20.00 vardiyasıyla çakışıyor.", reason.GetProperty("message").GetString());
    }

    [Fact]
    public async Task UnhandledException_Returns500InternalWithoutExceptionDetails()
    {
        var response = await client.GetAsync("/api/test-errors/unhandled");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.DoesNotContain("secret internal failure detail", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("InvalidOperationException", body, StringComparison.OrdinalIgnoreCase);

        using var document = JsonDocument.Parse(body);
        var root = document.RootElement;

        Assert.Equal("INTERNAL", root.GetProperty("code").GetString());
        Assert.Equal("Beklenmeyen bir hata oluştu.", root.GetProperty("message").GetString());
        AssertEmptyFieldsAndReasons(root);
    }

    [Fact]
    public async Task MissingRequiredField_Returns400ValidationWithCamelCaseFieldName()
    {
        var response = await client.PostAsJsonAsync(
            "/api/test-errors/validation",
            new { dutyCode = "A" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        var root = document.RootElement;

        Assert.Equal("VALIDATION", root.GetProperty("code").GetString());
        Assert.Equal("Girdi geçersiz.", root.GetProperty("message").GetString());

        var fields = root.GetProperty("fields");
        Assert.Equal(JsonValueKind.Object, fields.ValueKind);
        Assert.True(fields.TryGetProperty("employeeId", out var employeeIdError));
        Assert.False(string.IsNullOrWhiteSpace(employeeIdError.GetString()));
        Assert.False(fields.TryGetProperty("EmployeeId", out _));

        var reasons = root.GetProperty("reasons");
        Assert.Equal(JsonValueKind.Array, reasons.ValueKind);
        Assert.Empty(reasons.EnumerateArray());
    }

    [Fact]
    public async Task MalformedJsonBody_Returns400Validation()
    {
        using var content = new StringContent("{ invalid json", Encoding.UTF8, "application/json");
        var response = await client.PostAsync("/api/test-errors/validation", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        var root = document.RootElement;

        Assert.Equal("VALIDATION", root.GetProperty("code").GetString());
        Assert.Equal("Girdi geçersiz.", root.GetProperty("message").GetString());
        AssertEmptyFieldsAndReasons(root);
    }

    [Fact]
    public async Task UnknownRouteWithoutToken_Returns401UnauthorizedErrorBody()
    {
        var response = await client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        var root = document.RootElement;

        Assert.Equal("UNAUTHORIZED", root.GetProperty("code").GetString());
        Assert.Equal("Giriş yapılmamış veya oturumun süresi dolmuş.", root.GetProperty("message").GetString());
        AssertEmptyFieldsAndReasons(root);
    }

    [Fact]
    public async Task Empty401Response_ReturnsUnauthorizedErrorBody()
    {
        var response = await client.GetAsync("/api/test-errors/unauthorized");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        var root = document.RootElement;

        Assert.Equal("UNAUTHORIZED", root.GetProperty("code").GetString());
        Assert.Equal("Giriş yapılmamış veya oturumun süresi dolmuş.", root.GetProperty("message").GetString());
        AssertEmptyFieldsAndReasons(root);
    }

    [Fact]
    public async Task Empty403Response_ReturnsForbiddenErrorBody()
    {
        var response = await client.GetAsync("/api/test-errors/forbidden");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        var root = document.RootElement;

        Assert.Equal("FORBIDDEN", root.GetProperty("code").GetString());
        Assert.Equal("Bu işlem için yetkin yok.", root.GetProperty("message").GetString());
        AssertEmptyFieldsAndReasons(root);
    }

    [Fact]
    public async Task ErrorResponseWithExistingBody_IsNotOverwrittenByStatusCodePages()
    {
        var response = await client.GetAsync("/api/test-errors/existing-body");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        var root = document.RootElement;

        Assert.Equal("CUSTOM_CODE", root.GetProperty("code").GetString());
        Assert.Equal("Özel mesaj.", root.GetProperty("message").GetString());
        AssertEmptyFieldsAndReasons(root);
    }

    private static async Task<JsonDocument> ReadJsonDocumentAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
        var stream = await response.Content.ReadAsStreamAsync();
        return await JsonDocument.ParseAsync(stream);
    }

    private static void AssertEmptyFieldsAndReasons(JsonElement root)
    {
        var fields = root.GetProperty("fields");
        Assert.Equal(JsonValueKind.Object, fields.ValueKind);
        Assert.Empty(fields.EnumerateObject());

        var reasons = root.GetProperty("reasons");
        Assert.Equal(JsonValueKind.Array, reasons.ValueKind);
        Assert.Empty(reasons.EnumerateArray());
    }
}

public sealed class ErrorHandlingWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("JWT_KEY", "shiftplan-error-tests-only-key-0123456789abcdefghijklmnopqrstuvwxy");
        builder.UseSetting("ConnectionStrings:Default", "Data Source=:memory:");
        builder.ConfigureServices(services =>
        {
            services.AddControllers()
                .AddApplicationPart(typeof(ErrorHandlingTestController).Assembly);
        });
    }
}

[ApiController]
[AllowAnonymous]
[Route("api/test-errors")]
public sealed class ErrorHandlingTestController : ControllerBase
{
    [HttpGet("api-exception")]
    public IActionResult ThrowApiException()
    {
        throw new ApiException(
            StatusCodes.Status409Conflict,
            "REQUIREMENT_FULL",
            "Bu görev için gerekli personel sayısı doldu.",
            reasons: [new ErrorReason("OVERLAP", "21.12 20.00 vardiyasıyla çakışıyor.")]);
    }

    [HttpGet("unhandled")]
    public IActionResult ThrowUnhandled()
    {
        throw new InvalidOperationException("secret internal failure detail");
    }

    [HttpPost("validation")]
    public IActionResult Validate([FromBody] ValidationTestRequest request) => Ok(request);

    [HttpGet("unauthorized")]
    public IActionResult ReturnUnauthorized() => StatusCode(StatusCodes.Status401Unauthorized);

    [HttpGet("forbidden")]
    public IActionResult ReturnForbidden() => StatusCode(StatusCodes.Status403Forbidden);

    [HttpGet("existing-body")]
    public IActionResult ReturnExistingBody() =>
        StatusCode(StatusCodes.Status409Conflict, new ErrorResponse("CUSTOM_CODE", "Özel mesaj."));
}

public sealed class ValidationTestRequest
{
    [Required]
    public string? EmployeeId { get; set; }

    [Required]
    public string? DutyCode { get; set; }
}
