using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Services;

// server/.env dosyasını okur. Bilgisayarda zaten tanımlı bir ortam değişkeni varsa o geçerli kalır.
DotNetEnv.Env.NoClobber().TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured.");

builder.Services.AddDbContext<DataContext>(options =>
    options.UseSqlite(connectionString));

builder.Services.AddControllers().AddErrorResponses();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<DataContext>();
        db.Database.Migrate();
        DbSeeder.Seed(db);
    }

    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseErrorResponses();

app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program;
