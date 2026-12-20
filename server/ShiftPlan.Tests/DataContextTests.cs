using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Tests;

public class DataContextTests
{
    [Fact]
    public void Migrate_OnEmptyDatabase_AppliesAllMigrationsAndCreatesEmptyTables()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var migrations = context.Database.GetMigrations().ToArray();
        Assert.NotEmpty(migrations);
        Assert.Equal(migrations, context.Database.GetAppliedMigrations().ToArray());
        Assert.Empty(context.Database.GetPendingMigrations());

        Assert.Empty(context.Users);
        Assert.Empty(context.Duties);
        Assert.Empty(context.UserDuties);
        Assert.Empty(context.Availabilities);
        Assert.Empty(context.PlanningRules);
        Assert.Empty(context.ScheduleVersions);
        Assert.Empty(context.Shifts);
        Assert.Empty(context.ShiftRequirements);
        Assert.Empty(context.Assignments);
        Assert.Empty(context.Requests);
        Assert.Empty(context.Absences);
        Assert.Empty(context.Notifications);
    }

    [Fact]
    public void SaveChanges_WhenUserCodeAlreadyExists_ThrowsUniqueConstraintViolation()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        context.Users.Add(new User
        {
            Code = "G001",
            FullName = "İlk Çalışan",
            Role = UserRole.Employee
        });
        context.SaveChanges();

        context.Users.Add(new User
        {
            Code = "G001",
            FullName = "İkinci Çalışan",
            Role = UserRole.Employee
        });

        var exception = Assert.Throws<DbUpdateException>(() => context.SaveChanges());
        var sqliteException = Assert.IsType<SqliteException>(exception.InnerException);
        Assert.Equal(19, sqliteException.SqliteErrorCode);
        Assert.Equal(2067, sqliteException.SqliteExtendedErrorCode);

        using var verificationContext = database.CreateContext();
        Assert.Equal("İlk Çalışan", Assert.Single(verificationContext.Users).FullName);
    }

    [Fact]
    public void SaveChanges_WhenRequestVersionChangedInAnotherContext_ThrowsConcurrencyException()
    {
        using var database = new SqliteTestDatabase();
        using (var setupContext = database.CreateContext())
        {
            setupContext.Requests.Add(new Request
            {
                User = new User
                {
                    Code = "G001",
                    FullName = "İzin İsteyen Çalışan",
                    Role = UserRole.Employee
                },
                Type = RequestType.Leave,
                Status = RequestStatus.Pending,
                CreatedAt = new DateTime(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc),
                Start = new DateTime(2026, 12, 24),
                End = new DateTime(2026, 12, 25)
            });
            setupContext.SaveChanges();
        }

        using var staleContext = database.CreateContext();
        var staleRequest = staleContext.Requests.Single();
        Assert.Equal(1, staleRequest.Version);

        using (var currentContext = database.CreateContext())
        {
            var currentRequest = currentContext.Requests.Single();
            currentRequest.Status = RequestStatus.Approved;
            currentRequest.Version++;
            currentContext.SaveChanges();
        }

        staleRequest.Status = RequestStatus.Rejected;
        staleRequest.Version++;

        Assert.Throws<DbUpdateConcurrencyException>(() => staleContext.SaveChanges());

        using var verificationContext = database.CreateContext();
        var savedRequest = verificationContext.Requests.Single();
        Assert.Equal(RequestStatus.Approved, savedRequest.Status);
        Assert.Equal(2, savedRequest.Version);
    }
}
