using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Services;

// server/.env dosyasını okur. Bilgisayarda zaten tanımlı bir ortam değişkeni varsa o geçerli kalır.
DotNetEnv.Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

builder.Services.AddDbContext<DataContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .AddErrorResponses();
builder.Services.AddAuth(builder.Configuration);
builder.Services.AddPlanning();
builder.Services.AddEmployees();
builder.Services.AddRequests();
builder.Services.AddNotificationsAndAbsences();
builder.Services.AddCompletion();

// Web uygulaması aynı bilgisayarda başka porttan (8081) açılır. Tarayıcı izin verilmezse istekleri engeller.
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .SetIsOriginAllowed(origin => new Uri(origin).IsLoopback)
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<DataContext>();
        db.Database.Migrate();
        DbSeeder.Seed(db, scope.ServiceProvider.GetRequiredService<IPasswordHasher>());
    }

    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.UseErrorResponses();

app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapControllers();

app.Run();

public partial class Program;
