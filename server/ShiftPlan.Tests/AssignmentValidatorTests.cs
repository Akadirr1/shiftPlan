using Microsoft.Extensions.DependencyInjection;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;
using ShiftPlan.Api.Repositories;
using ShiftPlan.Api.Rules;
using ShiftPlan.Api.Services;

namespace ShiftPlan.Tests;

public class AssignmentValidatorTests
{
    private static readonly DateTime WeekStart = new(2026, 12, 21);

    [Fact]
    public async Task ValidateAsync_SeveralRulesFail_ReturnsAllViolationsInOrder()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        var duty = await AddDutyAsync(context);
        await AddPlanningRuleAsync(context, 48);
        var shift = new TimeRange(WeekStart.AddDays(1).AddHours(8), WeekStart.AddDays(1).AddHours(20));
        var leave = new TimeRange(WeekStart.AddDays(1).AddHours(14), WeekStart.AddDays(1).AddHours(16));
        var employee = new EmployeeAvailability(7, true, [], [], [leave]);
        var reader = new FakeEmployeeAvailabilityReader(employee);
        var validator = CreateValidator(context, reader);
        var check = new AssignmentCheck(7, duty.Id, shift,
        [
            new(WeekStart, WeekStart.AddHours(12)),
            new(WeekStart.AddDays(1).AddHours(7), WeekStart.AddDays(1).AddHours(20)),
            new(WeekStart.AddDays(3).AddHours(8), WeekStart.AddDays(3).AddHours(20))
        ]);

        var violations = await validator.ValidateAsync(check);

        Assert.Equal(new RuleViolation[]
        {
            new("OVERLAP", "22.12 07.00 vardiyasıyla çakışıyor."),
            new("NO_AVAILABILITY_RECORD", "Bu hafta için müsaitlik girilmemiş."),
            new("MISSING_SKILL", "A görevine yetkin değil."),
            new("ON_LEAVE", "Bu saatlerde onaylı izni var."),
            new("WEEKLY_LIMIT", "21.12 haftasında 49 saat olur, üst sınır 48 saat.")
        }, violations);
    }

    [Fact]
    public async Task ValidateAsync_CustomRuleOrder_PreservesSuppliedOrder()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        var duty = await AddDutyAsync(context);
        var shift = new TimeRange(WeekStart.AddHours(8), WeekStart.AddHours(20));
        var employee = new EmployeeAvailability(7, true, [], [], []);
        var reader = new FakeEmployeeAvailabilityReader(employee);
        var validator = CreateValidator(context, reader, [new SkillRule(), new AvailabilityRule()]);

        var violations = await validator.ValidateAsync(new AssignmentCheck(7, duty.Id, shift, []));

        Assert.Equal(new[] { "MISSING_SKILL", "NO_AVAILABILITY_RECORD" }, violations.Select(violation => violation.Code));
    }

    [Theory]
    [InlineData(null, 24, false)]
    [InlineData(48, 12, false)]
    [InlineData(48, 13, true)]
    public async Task ValidateAsync_WeeklyLimitSetting_AppliesOnlyConfiguredLimit(
        int? weeklyMaxHours,
        int shiftHours,
        bool exceedsLimit)
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        var duty = await AddDutyAsync(context);
        await AddPlanningRuleAsync(context, weeklyMaxHours);
        var start = WeekStart.AddDays(5).AddHours(8);
        var shift = new TimeRange(start, start.AddHours(shiftHours));
        var employee = new EmployeeAvailability(7, true, [duty.Id], [shift], []);
        var reader = new FakeEmployeeAvailabilityReader(employee);
        var validator = CreateValidator(context, reader);
        var check = new AssignmentCheck(7, duty.Id, shift, [new(WeekStart, WeekStart.AddHours(36))]);

        var violations = await validator.ValidateAsync(check);

        if (exceedsLimit)
        {
            Assert.Equal(
                new RuleViolation("WEEKLY_LIMIT", "21.12 haftasında 49 saat olur, üst sınır 48 saat."),
                Assert.Single(violations));
        }
        else
        {
            Assert.Empty(violations);
        }
    }

    [Fact]
    public async Task ValidateAsync_NoPlanningRule_DoesNotApplyWeeklyLimit()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        var duty = await AddDutyAsync(context);
        var shift = new TimeRange(WeekStart.AddDays(5), WeekStart.AddDays(6));
        var employee = new EmployeeAvailability(7, true, [duty.Id], [shift], []);
        var reader = new FakeEmployeeAvailabilityReader(employee);
        var validator = CreateValidator(context, reader);
        var check = new AssignmentCheck(7, duty.Id, shift, [new(WeekStart, WeekStart.AddHours(36))]);

        var violations = await validator.ValidateAsync(check);

        Assert.Empty(violations);
    }

    [Fact]
    public async Task ValidateAsync_WeeklyLimitChanges_SelectsCurrentRuleWithoutDuplicates()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        var duty = await AddDutyAsync(context);
        var planningRule = await AddPlanningRuleAsync(context, 48);
        var shift = new TimeRange(WeekStart.AddDays(5).AddHours(8), WeekStart.AddDays(5).AddHours(21));
        var employee = new EmployeeAvailability(7, true, [duty.Id], [shift], []);
        var reader = new FakeEmployeeAvailabilityReader(employee);
        var validator = CreateValidator(context, reader);
        var check = new AssignmentCheck(7, duty.Id, shift, [new(WeekStart, WeekStart.AddHours(36))]);

        Assert.Equal("WEEKLY_LIMIT", Assert.Single(await validator.ValidateAsync(check)).Code);

        planningRule.WeeklyMaxHours = null;
        await context.SaveChangesAsync();
        Assert.Empty(await validator.ValidateAsync(check));

        planningRule.WeeklyMaxHours = 48;
        await context.SaveChangesAsync();
        Assert.Equal("WEEKLY_LIMIT", Assert.Single(await validator.ValidateAsync(check)).Code);
    }

    [Fact]
    public async Task ValidateAsync_MissingQualification_UsesDutyCodeFromRepository()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        var duty = await AddDutyAsync(context);
        var shift = new TimeRange(WeekStart.AddHours(8), WeekStart.AddHours(20));
        var employee = new EmployeeAvailability(7, true, [], [shift], []);
        var reader = new FakeEmployeeAvailabilityReader(employee);
        var validator = CreateValidator(context, reader);

        var violations = await validator.ValidateAsync(new AssignmentCheck(7, duty.Id, shift, []));

        Assert.Equal(new RuleViolation("MISSING_SKILL", "A görevine yetkin değil."), Assert.Single(violations));
    }

    [Fact]
    public async Task ValidateAsync_UnknownDuty_Throws404BeforeReadingAvailability()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        var employee = new EmployeeAvailability(7, true, [], [], []);
        var reader = new FakeEmployeeAvailabilityReader(employee);
        var validator = CreateValidator(context, reader);
        var shift = new TimeRange(WeekStart.AddHours(8), WeekStart.AddHours(20));
        var check = new AssignmentCheck(7, 999, shift, []);

        var exception = await Assert.ThrowsAsync<ApiException>(() => validator.ValidateAsync(check));

        Assert.Equal(404, exception.StatusCode);
        Assert.Equal("NOT_FOUND", exception.Code);
        Assert.Equal("Görev bulunamadı.", exception.Message);
        Assert.Empty(reader.Calls);
    }

    public static TheoryData<TimeRange, DateTime, DateTime> AvailabilityWindows => new()
    {
        {
            new TimeRange(WeekStart.AddHours(8), WeekStart.AddHours(20)),
            WeekStart,
            WeekStart.AddDays(7)
        },
        {
            new TimeRange(WeekStart.AddDays(6).AddHours(20), WeekStart.AddDays(7).AddHours(8)),
            WeekStart,
            WeekStart.AddDays(14)
        },
        {
            new TimeRange(WeekStart.AddDays(6).AddHours(20), WeekStart.AddDays(7)),
            WeekStart,
            WeekStart.AddDays(7)
        },
        {
            new TimeRange(WeekStart.AddDays(6).AddHours(20), WeekStart.AddDays(7).AddTicks(1)),
            WeekStart,
            WeekStart.AddDays(14)
        },
        {
            new TimeRange(WeekStart.AddDays(7), WeekStart.AddDays(7).AddHours(8)),
            WeekStart.AddDays(7),
            WeekStart.AddDays(14)
        },
        {
            new TimeRange(WeekStart.AddDays(6).AddHours(20), WeekStart.AddDays(14).AddHours(8)),
            WeekStart,
            WeekStart.AddDays(21)
        }
    };

    [Theory]
    [MemberData(nameof(AvailabilityWindows))]
    public async Task ValidateAsync_ShiftTouchesWeeks_ReadsWholeWeeksAndForwardsCancellation(
        TimeRange shift,
        DateTime expectedFrom,
        DateTime expectedTo)
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        using var cancellation = new CancellationTokenSource();
        var duty = await AddDutyAsync(context);
        var employee = new EmployeeAvailability(7, true, [duty.Id], [shift], []);
        var reader = new FakeEmployeeAvailabilityReader(employee);
        var validator = CreateValidator(context, reader);

        var violations = await validator.ValidateAsync(new AssignmentCheck(7, duty.Id, shift, []), cancellation.Token);

        Assert.Empty(violations);
        var call = Assert.Single(reader.Calls);
        Assert.Equal(7, call.UserId);
        Assert.Equal(expectedFrom, call.From);
        Assert.Equal(expectedTo, call.To);
        Assert.Equal(cancellation.Token, call.CancellationToken);
    }

    [Fact]
    public void AddPlanning_AssignmentRules_RegistersSingletonsInOrderAndScopedValidator()
    {
        var services = new ServiceCollection();

        services.AddPlanning();
        services.AddEmployees();

        var ruleRegistrations = services.Where(service => service.ServiceType == typeof(IAssignmentRule)).ToArray();
        Assert.Equal(new[]
        {
            typeof(OverlapRule),
            typeof(AvailabilityRule),
            typeof(SkillRule),
            typeof(ApprovedLeaveRule)
        }, ruleRegistrations.Select(service => service.ImplementationType));
        Assert.All(ruleRegistrations, service => Assert.Equal(ServiceLifetime.Singleton, service.Lifetime));
        var validator = Assert.Single(services, service => service.ServiceType == typeof(IAssignmentValidator));
        Assert.Equal(typeof(AssignmentValidator), validator.ImplementationType);
        Assert.Equal(ServiceLifetime.Scoped, validator.Lifetime);
        var reader = Assert.Single(services, service => service.ServiceType == typeof(IEmployeeAvailabilityReader));
        Assert.Equal(typeof(EmployeeAvailabilityReader), reader.ImplementationType);
        Assert.Equal(ServiceLifetime.Scoped, reader.Lifetime);
        Assert.DoesNotContain(services, service => service.ServiceType == typeof(AssignmentValidator));
    }

    private static AssignmentValidator CreateValidator(
        DataContext context,
        IEmployeeAvailabilityReader reader,
        IEnumerable<IAssignmentRule>? rules = null)
    {
        return new AssignmentValidator(
            rules ?? [new OverlapRule(), new AvailabilityRule(), new SkillRule(), new ApprovedLeaveRule()],
            reader,
            new DutyRepository(context),
            new PlanningRuleRepository(context),
            new WorkHoursCalculator());
    }

    private static async Task<Duty> AddDutyAsync(DataContext context)
    {
        var duty = new Duty { Code = "A", Name = "Giriş kontrol" };
        context.Duties.Add(duty);
        await context.SaveChangesAsync();
        return duty;
    }

    private static async Task<PlanningRule> AddPlanningRuleAsync(DataContext context, int? weeklyMaxHours)
    {
        var planningRule = new PlanningRule
        {
            PeriodStart = new DateOnly(2026, 12, 14),
            PeriodEnd = new DateOnly(2027, 1, 11),
            WeeklyTargetHours = 45,
            WeeklyMaxHours = weeklyMaxHours
        };
        context.PlanningRules.Add(planningRule);
        await context.SaveChangesAsync();
        return planningRule;
    }

    private sealed class FakeEmployeeAvailabilityReader(EmployeeAvailability employee) : IEmployeeAvailabilityReader
    {
        public List<(int UserId, DateTime From, DateTime To, CancellationToken CancellationToken)> Calls { get; } = [];

        public Task<EmployeeAvailability> GetAsync(
            int userId,
            DateTime from,
            DateTime to,
            CancellationToken cancellationToken = default)
        {
            Calls.Add((userId, from, to, cancellationToken));
            return Task.FromResult(employee);
        }
    }
}
