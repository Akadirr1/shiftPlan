using System.Globalization;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Rules;
using ShiftPlan.Api.Services;

namespace ShiftPlan.Tests;

public class AssignmentRuleTests
{
    private static readonly DateTime WeekStart = new(2026, 12, 21);

    [Theory]
    [InlineData(7, true)]
    [InlineData(8, false)]
    public void Check_ShiftAfterNightShift_RejectsOnlyOverlappingStart(int startHour, bool hasOverlap)
    {
        var context = CreateContext(CreateShift(1, startHour, 12), otherShifts: [CreateShift(0, 20, 12)]);

        var violations = new OverlapRule().Check(context).ToArray();

        if (hasOverlap)
        {
            Assert.Equal(new RuleViolation("OVERLAP", "21.12 20.00 vardiyasıyla çakışıyor."), Assert.Single(violations));
        }
        else
        {
            Assert.Empty(violations);
        }
    }

    [Fact]
    public void Check_SeveralOverlappingShifts_ReturnsOneViolationPerShift()
    {
        var context = CreateContext(CreateShift(0, 8, 12), otherShifts:
        [
            CreateShift(0, 7, 2),
            CreateShift(0, 10, 2),
            CreateShift(0, 6, 16),
            CreateShift(0, 20, 12)
        ]);

        var violations = new OverlapRule().Check(context).ToArray();

        Assert.Equal(new RuleViolation[]
        {
            new("OVERLAP", "21.12 07.00 vardiyasıyla çakışıyor."),
            new("OVERLAP", "21.12 10.00 vardiyasıyla çakışıyor."),
            new("OVERLAP", "21.12 06.00 vardiyasıyla çakışıyor.")
        }, violations);
    }

    [Fact]
    public void Check_NoOtherShifts_ReturnsNoOverlap()
    {
        var context = CreateContext(CreateShift(0, 8, 12));

        Assert.Empty(new OverlapRule().Check(context));
    }

    [Fact]
    public void Check_EmptyAvailability_ReturnsOnlyMissingRecord()
    {
        var context = CreateContext(CreateShift(0, 8, 12), available: []);

        var violation = Assert.Single(new AvailabilityRule().Check(context));

        Assert.Equal(new RuleViolation("NO_AVAILABILITY_RECORD", "Bu hafta için müsaitlik girilmemiş."), violation);
    }

    [Fact]
    public void Check_FullyAvailable_ReturnsNoAvailabilityViolation()
    {
        var shift = CreateShift(0, 8, 12);
        var context = CreateContext(shift, available: [shift]);

        Assert.Empty(new AvailabilityRule().Check(context));
    }

    [Fact]
    public void Check_UnsortedAdjacentAvailability_CoversWholeShift()
    {
        var context = CreateContext(CreateShift(0, 8, 12), available:
        [
            CreateShift(0, 14, 6),
            CreateShift(0, 8, 6)
        ]);

        Assert.Empty(new AvailabilityRule().Check(context));
    }

    [Fact]
    public void Check_OverlappingAndNestedAvailability_CoversWholeShift()
    {
        var context = CreateContext(CreateShift(0, 8, 12), available:
        [
            CreateShift(0, 14, 6),
            CreateShift(0, 9, 1),
            CreateShift(0, 7, 9),
            CreateShift(1, 8, 12)
        ]);

        Assert.Empty(new AvailabilityRule().Check(context));
    }

    [Fact]
    public void Check_GapInAvailability_ReturnsNotAvailable()
    {
        var context = CreateContext(CreateShift(0, 8, 12), available:
        [
            CreateShift(0, 8, 6),
            CreateShift(0, 15, 5)
        ]);

        var violation = Assert.Single(new AvailabilityRule().Check(context));

        Assert.Equal(new RuleViolation("NOT_AVAILABLE", "Müsait olduğu saatlerin dışında."), violation);
    }

    [Theory]
    [InlineData(9, 11)]
    [InlineData(8, 11)]
    [InlineData(20, 4)]
    [InlineData(0, 8)]
    public void Check_AvailabilityDoesNotCoverShift_ReturnsNotAvailable(int startHour, int hours)
    {
        var context = CreateContext(CreateShift(0, 8, 12), available: [CreateShift(0, startHour, hours)]);

        Assert.Equal("NOT_AVAILABLE", Assert.Single(new AvailabilityRule().Check(context)).Code);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Check_DutyQualification_RejectsOnlyMissingSkill(bool isQualified)
    {
        int[] dutyIds = isQualified ? [1, 2] : [2];
        var context = CreateContext(CreateShift(0, 8, 12), dutyIds: dutyIds);

        var violations = new SkillRule().Check(context).ToArray();

        if (isQualified)
        {
            Assert.Empty(violations);
        }
        else
        {
            Assert.Equal(new RuleViolation("MISSING_SKILL", "A görevine yetkin değil."), Assert.Single(violations));
        }
    }

    [Fact]
    public void Check_AvailableShiftContainsApprovedLeave_ReturnsOnLeave()
    {
        var shift = CreateShift(0, 8, 12);
        var context = CreateContext(shift, available: [shift], approvedLeaves: [CreateShift(0, 14, 2)]);

        Assert.Empty(new AvailabilityRule().Check(context));
        Assert.Equal(
            new RuleViolation("ON_LEAVE", "Bu saatlerde onaylı izni var."),
            Assert.Single(new ApprovedLeaveRule().Check(context)));
    }

    [Fact]
    public void Check_SeveralOverlappingLeaves_ReturnsOnLeaveOnce()
    {
        var context = CreateContext(CreateShift(0, 8, 12), approvedLeaves:
        [
            CreateShift(0, 7, 2),
            CreateShift(0, 14, 2),
            CreateShift(0, 6, 16)
        ]);

        Assert.Equal("ON_LEAVE", Assert.Single(new ApprovedLeaveRule().Check(context)).Code);
    }

    [Theory]
    [InlineData(0, 8)]
    [InlineData(20, 4)]
    [InlineData(22, 2)]
    public void Check_LeaveOutsideShift_ReturnsNoLeaveViolation(int startHour, int hours)
    {
        var context = CreateContext(CreateShift(0, 8, 12), approvedLeaves: [CreateShift(0, startHour, hours)]);

        Assert.Empty(new ApprovedLeaveRule().Check(context));
    }

    [Fact]
    public void Check_NoApprovedLeave_ReturnsNoLeaveViolation()
    {
        var context = CreateContext(CreateShift(0, 8, 12));

        Assert.Empty(new ApprovedLeaveRule().Check(context));
    }

    [Theory]
    [InlineData(12, false)]
    [InlineData(13, true)]
    public void Check_WeeklyTotalAtOrAboveLimit_RejectsOnlyAbove48(int hours, bool exceedsLimit)
    {
        var context = CreateContext(CreateShift(5, 8, hours), otherShifts:
        [
            CreateShift(0, 8, 10),
            CreateShift(1, 8, 14),
            CreateShift(3, 8, 12)
        ]);

        var violations = new WeeklyLimitRule(48, new WorkHoursCalculator()).Check(context).ToArray();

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

    [Theory]
    [InlineData(44, 40)]
    [InlineData(45, 40)]
    [InlineData(44, 41)]
    [InlineData(45, 41)]
    public void Check_ShiftCrossesWeekBoundary_CountsOnlyHoursInsideEachWeek(int firstWeekHours, int secondWeekHours)
    {
        var context = CreateContext(CreateShift(6, 20, 12), otherShifts:
        [
            CreateShift(0, 0, firstWeekHours),
            CreateShift(7, 8, secondWeekHours)
        ]);

        var violations = new WeeklyLimitRule(48, new WorkHoursCalculator()).Check(context).ToArray();

        var expected = new List<RuleViolation>();
        if (firstWeekHours == 45)
        {
            expected.Add(new RuleViolation("WEEKLY_LIMIT", "21.12 haftasında 49 saat olur, üst sınır 48 saat."));
        }
        if (secondWeekHours == 41)
        {
            expected.Add(new RuleViolation("WEEKLY_LIMIT", "28.12 haftasında 49 saat olur, üst sınır 48 saat."));
        }
        Assert.Equal(expected, violations);
    }

    [Fact]
    public void Check_ShiftEndsAtMondayMidnight_DoesNotCheckFollowingWeek()
    {
        var context = CreateContext(CreateShift(6, 20, 4), otherShifts:
        [
            CreateShift(0, 0, 44),
            CreateShift(7, 0, 60)
        ]);

        Assert.Empty(new WeeklyLimitRule(48, new WorkHoursCalculator()).Check(context));
    }

    [Fact]
    public void Check_OverloadedWeekOutsideShift_DoesNotRejectAssignment()
    {
        var context = CreateContext(CreateShift(0, 8, 12), otherShifts: [CreateShift(-7, 0, 60)]);

        Assert.Empty(new WeeklyLimitRule(48, new WorkHoursCalculator()).Check(context));
    }

    [Fact]
    public void Check_ShiftTouchesThreeWeeks_ChecksMiddleWeek()
    {
        var context = CreateContext(new TimeRange(WeekStart.AddDays(6).AddHours(20), WeekStart.AddDays(14).AddHours(8)));

        var violation = Assert.Single(new WeeklyLimitRule(48, new WorkHoursCalculator()).Check(context));

        Assert.Equal(new RuleViolation("WEEKLY_LIMIT", "28.12 haftasında 168 saat olur, üst sınır 48 saat."), violation);
    }

    [Fact]
    public void Check_DifferentCulture_UsesInvariantDatesAndFractionalHours()
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("ar-SA");
            var overlapContext = CreateContext(CreateShift(1, 7, 12), otherShifts: [CreateShift(0, 20, 12)]);
            var limitContext = CreateContext(CreateShift(5, 8, 13.25), otherShifts: [CreateShift(0, 0, 36)]);

            var overlap = Assert.Single(new OverlapRule().Check(overlapContext));
            var weeklyLimit = Assert.Single(new WeeklyLimitRule(48, new WorkHoursCalculator()).Check(limitContext));

            Assert.Equal("21.12 20.00 vardiyasıyla çakışıyor.", overlap.Message);
            Assert.Equal("21.12 haftasında 49.25 saat olur, üst sınır 48 saat.", weeklyLimit.Message);
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    private static TimeRange CreateShift(int dayOffset, double startHour, double hours)
    {
        var start = WeekStart.AddDays(dayOffset).AddHours(startHour);
        return new TimeRange(start, start.AddHours(hours));
    }

    private static AssignmentRuleContext CreateContext(
        TimeRange shift,
        IReadOnlyList<TimeRange>? otherShifts = null,
        IReadOnlyList<int>? dutyIds = null,
        IReadOnlyList<TimeRange>? available = null,
        IReadOnlyList<TimeRange>? approvedLeaves = null)
    {
        var check = new AssignmentCheck(7, 1, shift, otherShifts ?? []);
        var employee = new EmployeeAvailability(7, true, dutyIds ?? [1], available ?? [shift], approvedLeaves ?? []);
        return new AssignmentRuleContext(check, "A", employee);
    }
}
