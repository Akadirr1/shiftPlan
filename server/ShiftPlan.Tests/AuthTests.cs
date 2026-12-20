using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Tests;

public sealed class AuthTests : IClassFixture<AuthWebApplicationFactory>
{
    private const string DifferentJwtKey = "Different-Test-Jwt-Signing-Key-64-Bytes-Long-For-HS256-Testing!!";

    private readonly AuthWebApplicationFactory factory;
    private readonly HttpClient client;

    public AuthTests(AuthWebApplicationFactory factory)
    {
        this.factory = factory;
        client = factory.CreateClient();
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokenExpiryAndEmployeeUser()
    {
        var before = DateTime.UtcNow;

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { code = "G001", password = AuthWebApplicationFactory.EmployeePassword });

        var after = DateTime.UtcNow;

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        var root = document.RootElement;

        var token = root.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));

        var expiresAt = root.GetProperty("expiresAt").GetDateTimeOffset().UtcDateTime;
        Assert.InRange(expiresAt, before.AddHours(8).AddMinutes(-1), after.AddHours(8).AddMinutes(1));

        var user = root.GetProperty("user");
        Assert.True(user.GetProperty("id").GetInt32() > 0);
        Assert.Equal("G001", user.GetProperty("code").GetString());
        Assert.Equal("Deniz Kaya", user.GetProperty("fullName").GetString());

        var role = user.GetProperty("role");
        Assert.Equal(JsonValueKind.String, role.ValueKind);
        Assert.Equal("Employee", role.GetString());
    }

    [Fact]
    public async Task Login_InvalidPasswordUnknownCodeAndInactiveUser_ReturnIdentical401InvalidCredentials()
    {
        var wrongPasswordResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { code = "G001", password = "wrong-password-123" });
        var unknownCodeResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { code = "G999", password = AuthWebApplicationFactory.EmployeePassword });
        var inactiveUserResponse = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { code = "G009", password = AuthWebApplicationFactory.EmployeePassword });

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPasswordResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownCodeResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, inactiveUserResponse.StatusCode);

        var wrongPasswordBody = await wrongPasswordResponse.Content.ReadAsStringAsync();
        var unknownCodeBody = await unknownCodeResponse.Content.ReadAsStringAsync();
        var inactiveUserBody = await inactiveUserResponse.Content.ReadAsStringAsync();

        Assert.Equal(wrongPasswordBody, unknownCodeBody);
        Assert.Equal(wrongPasswordBody, inactiveUserBody);

        using var document = JsonDocument.Parse(wrongPasswordBody);
        var root = document.RootElement;

        Assert.Equal("INVALID_CREDENTIALS", root.GetProperty("code").GetString());
        Assert.Equal("Kod veya parola hatalı.", root.GetProperty("message").GetString());
        AssertEmptyFieldsAndReasons(root);
    }

    [Fact]
    public async Task Login_EmptyPassword_Returns400Validation()
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new { code = "G001", password = "" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        Assert.Equal("VALIDATION", document.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Me_ValidToken_ReturnsProfileWithDuties()
    {
        var token = await LoginAndGetTokenAsync(client, "G001", AuthWebApplicationFactory.EmployeePassword);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        var root = document.RootElement;

        Assert.True(root.GetProperty("id").GetInt32() > 0);
        Assert.Equal("G001", root.GetProperty("code").GetString());
        Assert.Equal("Deniz Kaya", root.GetProperty("fullName").GetString());
        Assert.Equal(JsonValueKind.String, root.GetProperty("role").ValueKind);
        Assert.Equal("Employee", root.GetProperty("role").GetString());

        var duties = root.GetProperty("duties")
            .EnumerateArray()
            .Select(duty => duty.GetString())
            .ToArray();
        Assert.Equal(new[] { "A" }, duties);
    }

    [Fact]
    public async Task Me_MissingToken_Returns401Unauthorized()
    {
        var response = await client.GetAsync("/api/me");

        await AssertUnauthorizedAsync(response);
    }

    [Fact]
    public async Task Me_MalformedToken_Returns401Unauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-valid-jwt");

        var response = await client.SendAsync(request);

        await AssertUnauthorizedAsync(response);
    }

    [Fact]
    public async Task Me_ExpiredToken_Returns401Unauthorized()
    {
        var expiredToken = CreateJwtToken(
            signingKey: AuthWebApplicationFactory.DefaultJwtKey,
            userId: "2",
            role: "Employee",
            notBefore: DateTime.UtcNow.AddHours(-2),
            expires: DateTime.UtcNow.AddHours(-1));

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", expiredToken);

        var response = await client.SendAsync(request);

        await AssertUnauthorizedAsync(response);
    }

    [Fact]
    public async Task Me_TokenSignedWithDifferentKey_Returns401Unauthorized()
    {
        var foreignToken = CreateJwtToken(
            signingKey: DifferentJwtKey,
            userId: "2",
            role: "Employee",
            notBefore: DateTime.UtcNow.AddMinutes(-5),
            expires: DateTime.UtcNow.AddHours(1));

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", foreignToken);

        var response = await client.SendAsync(request);

        await AssertUnauthorizedAsync(response);
    }

    [Fact]
    public async Task ManagerOnlyEndpoint_EmployeeToken_Returns403Forbidden()
    {
        var employeeToken = await LoginAndGetTokenAsync(client, "G001", AuthWebApplicationFactory.EmployeePassword);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/test-auth/manager-only");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", employeeToken);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        Assert.Equal("FORBIDDEN", document.RootElement.GetProperty("code").GetString());
        AssertEmptyFieldsAndReasons(document.RootElement);
    }

    [Fact]
    public async Task ManagerOnlyEndpoint_ManagerToken_Returns200Ok()
    {
        var managerToken = await LoginAndGetTokenAsync(client, "Y001", AuthWebApplicationFactory.ManagerPassword);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/test-auth/manager-only");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", managerToken);

        var response = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SeededUsers_SamePassword_StoreDistinctArgon2idHashesWithoutPlaintext()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DataContext>();

        var g001 = await db.Users.AsNoTracking().SingleAsync(user => user.Code == "G001");
        var g002 = await db.Users.AsNoTracking().SingleAsync(user => user.Code == "G002");

        Assert.False(string.IsNullOrWhiteSpace(g001.PasswordHash));
        Assert.False(string.IsNullOrWhiteSpace(g002.PasswordHash));
        Assert.StartsWith("$argon2id$", g001.PasswordHash, StringComparison.Ordinal);
        Assert.StartsWith("$argon2id$", g002.PasswordHash, StringComparison.Ordinal);
        Assert.DoesNotContain(AuthWebApplicationFactory.EmployeePassword, g001.PasswordHash, StringComparison.Ordinal);
        Assert.DoesNotContain(AuthWebApplicationFactory.EmployeePassword, g002.PasswordHash, StringComparison.Ordinal);
        Assert.NotEqual(g001.PasswordHash, g002.PasswordHash);
    }

    [Fact]
    public async Task Login_ExceedingRateLimit_Returns429TooManyRequests()
    {
        await using var limitedFactory = new AuthWebApplicationFactory(
            AuthWebApplicationFactory.DefaultJwtKey,
            loginAttemptsPerMinute: 3);
        using var limitedClient = limitedFactory.CreateClient();

        for (var i = 0; i < 3; i++)
        {
            var attempt = await limitedClient.PostAsJsonAsync(
                "/api/auth/login",
                new { code = "G001", password = "wrong-password-123" });
            Assert.Equal(HttpStatusCode.Unauthorized, attempt.StatusCode);
        }

        var blockedResponse = await limitedClient.PostAsJsonAsync(
            "/api/auth/login",
            new { code = "G001", password = "wrong-password-123" });

        Assert.Equal(HttpStatusCode.TooManyRequests, blockedResponse.StatusCode);

        using var document = await ReadJsonDocumentAsync(blockedResponse);
        Assert.Equal("TOO_MANY_REQUESTS", document.RootElement.GetProperty("code").GetString());
        AssertEmptyFieldsAndReasons(document.RootElement);
    }

    [Theory]
    [InlineData("")]
    [InlineData("kisa")]
    public async Task Startup_InvalidJwtKey_ThrowsInvalidOperationException(string jwtKey)
    {
        await using var invalidFactory = new AuthWebApplicationFactory(jwtKey, loginAttemptsPerMinute: 100);

        Assert.Throws<InvalidOperationException>(() => invalidFactory.CreateClient());
    }

    private static async Task<string> LoginAndGetTokenAsync(HttpClient httpClient, string code, string password)
    {
        var response = await httpClient.PostAsJsonAsync("/api/auth/login", new { code, password });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        var token = document.RootElement.GetProperty("token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        return token;
    }

    private static string CreateJwtToken(
        string signingKey,
        string userId,
        string role,
        DateTime notBefore,
        DateTime expires)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: "ShiftPlan",
            audience: "ShiftPlan",
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, userId),
                new Claim("role", role)
            ],
            notBefore: notBefore,
            expires: expires,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static async Task AssertUnauthorizedAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        using var document = await ReadJsonDocumentAsync(response);
        Assert.Equal("UNAUTHORIZED", document.RootElement.GetProperty("code").GetString());
        AssertEmptyFieldsAndReasons(document.RootElement);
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

public sealed class AuthWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string DefaultJwtKey = "ShiftPlan-Test-Jwt-Signing-Key-64-Bytes-Long-For-HS256-Testing!!";
    public const string ManagerPassword = "manager-parola-123";
    public const string EmployeePassword = "calisan-parola-123";

    private readonly string jwtKey;
    private readonly int loginAttemptsPerMinute;
    private readonly SqliteConnection connection;

    public AuthWebApplicationFactory()
        : this(DefaultJwtKey, 100)
    {
    }

    internal AuthWebApplicationFactory(string jwtKey, int loginAttemptsPerMinute)
    {
        this.jwtKey = jwtKey;
        this.loginAttemptsPerMinute = loginAttemptsPerMinute;
        connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", "Data Source=:memory:");
        builder.UseSetting("JWT_KEY", jwtKey);
        builder.UseSetting("Auth:LoginAttemptsPerMinute", loginAttemptsPerMinute.ToString());

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["JWT_KEY"] = jwtKey,
                ["Auth:LoginAttemptsPerMinute"] = loginAttemptsPerMinute.ToString()
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<DataContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<DataContext>>();
            services.AddDbContext<DataContext>(options => options.UseSqlite(connection));

            services.AddControllers()
                .AddApplicationPart(typeof(AuthTestController).Assembly);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DataContext>();
        db.Database.Migrate();

        if (!db.Users.Any())
        {
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            SeedUsers(db, hasher);
        }

        return host;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            connection.Dispose();
        }
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await connection.DisposeAsync();
    }

    private static void SeedUsers(DataContext db, IPasswordHasher hasher)
    {
        var dutyA = new Duty { Code = "A", Name = "Giriş kontrol" };

        var manager = new User
        {
            Code = "Y001",
            FullName = "Ayşe Yılmaz",
            Role = UserRole.Manager,
            IsActive = true,
            PasswordHash = hasher.Hash(ManagerPassword)
        };

        var g001 = new User
        {
            Code = "G001",
            FullName = "Deniz Kaya",
            Role = UserRole.Employee,
            IsActive = true,
            PasswordHash = hasher.Hash(EmployeePassword),
            UserDuties = [new UserDuty { Duty = dutyA }]
        };

        var g002 = new User
        {
            Code = "G002",
            FullName = "Emre Çelik",
            Role = UserRole.Employee,
            IsActive = true,
            PasswordHash = hasher.Hash(EmployeePassword)
        };

        var g009 = new User
        {
            Code = "G009",
            FullName = "Pasif Çalışan",
            Role = UserRole.Employee,
            IsActive = false,
            PasswordHash = hasher.Hash(EmployeePassword)
        };

        db.Duties.Add(dutyA);
        db.Users.AddRange(manager, g001, g002, g009);
        db.SaveChanges();
    }
}

[ApiController]
[Route("api/test-auth")]
public sealed class AuthTestController : ControllerBase
{
    [HttpGet("manager-only")]
    [Authorize(Roles = "Manager")]
    public IActionResult ManagerOnly() => Ok(new { ok = true });
}
