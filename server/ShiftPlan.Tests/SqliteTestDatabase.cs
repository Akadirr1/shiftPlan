using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;

namespace ShiftPlan.Tests;

internal sealed class SqliteTestDatabase : IDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly DbContextOptions<DataContext> options;

    public SqliteTestDatabase()
    {
        connection.Open();
        options = new DbContextOptionsBuilder<DataContext>()
            .UseSqlite(connection)
            .Options;

        using var context = CreateContext();
        context.Database.Migrate();
    }

    public DataContext CreateContext() => new(options);

    public void Dispose() => connection.Dispose();
}
