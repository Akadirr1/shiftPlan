using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;
using ShiftPlan.Api.Services;

namespace ShiftPlan.Tests;

public sealed class CoverageCalculatorTests
{
    private readonly CoverageCalculator calculator = new();

    [Fact]
    public void Calculate_OneAssignedForTwoRequired_ReturnsOneOpen()
    {
        var shiftKey = Guid.NewGuid();
        var version = new ScheduleVersion
        {
            Shifts =
            [
                new Shift
                {
                    ShiftKey = shiftKey,
                    Start = new DateTime(2026, 12, 21, 8, 0, 0),
                    End = new DateTime(2026, 12, 21, 20, 0, 0),
                    Requirements =
                    [
                        new ShiftRequirement
                        {
                            DutyId = 1,
                            Required = 2,
                            Assignments = [new Assignment { UserId = 10 }]
                        }
                    ]
                }
            ]
        };

        var result = calculator.Calculate(version);

        Assert.Equal(1, result.TotalOpen);
        Assert.Equal(
            new RequirementCoverage(shiftKey, 1, 2, 1, 1),
            Assert.Single(result.Requirements));
    }

    [Fact]
    public void Calculate_OverAssignedDuty_DoesNotCoverAnotherDutyOpen()
    {
        var shiftKey = Guid.NewGuid();
        var version = new ScheduleVersion
        {
            Shifts =
            [
                new Shift
                {
                    ShiftKey = shiftKey,
                    Start = new DateTime(2026, 12, 21, 8, 0, 0),
                    End = new DateTime(2026, 12, 21, 20, 0, 0),
                    Requirements =
                    [
                        new ShiftRequirement
                        {
                            DutyId = 2,
                            Required = 1,
                            Assignments = []
                        },
                        new ShiftRequirement
                        {
                            DutyId = 1,
                            Required = 2,
                            Assignments =
                            [
                                new Assignment { UserId = 10 },
                                new Assignment { UserId = 11 },
                                new Assignment { UserId = 12 }
                            ]
                        }
                    ]
                }
            ]
        };

        var result = calculator.Calculate(version);

        Assert.Equal(1, result.TotalOpen);
        Assert.Equal(new RequirementCoverage[]
        {
            new(shiftKey, 1, 2, 3, 0),
            new(shiftKey, 2, 1, 0, 1)
        }, result.Requirements);
    }

    [Fact]
    public void Calculate_NoShifts_ReturnsZeroTotalOpenAndEmptyList()
    {
        var version = new ScheduleVersion();

        var result = calculator.Calculate(version);

        Assert.Equal(0, result.TotalOpen);
        Assert.Empty(result.Requirements);
    }

    [Fact]
    public void Calculate_MultipleShifts_SumsOpenAndOrdersByStartShiftKeyAndDuty()
    {
        var earlierShiftKey = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var secondShiftKey = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var version = new ScheduleVersion
        {
            Shifts =
            [
                new Shift
                {
                    ShiftKey = secondShiftKey,
                    Start = new DateTime(2026, 12, 21, 20, 0, 0),
                    End = new DateTime(2026, 12, 22, 8, 0, 0),
                    Requirements =
                    [
                        new ShiftRequirement
                        {
                            DutyId = 3,
                            Required = 2,
                            Assignments = []
                        }
                    ]
                },
                new Shift
                {
                    ShiftKey = earlierShiftKey,
                    Start = new DateTime(2026, 12, 21, 8, 0, 0),
                    End = new DateTime(2026, 12, 21, 20, 0, 0),
                    Requirements =
                    [
                        new ShiftRequirement
                        {
                            DutyId = 2,
                            Required = 2,
                            Assignments = [new Assignment { UserId = 10 }]
                        },
                        new ShiftRequirement
                        {
                            DutyId = 1,
                            Required = 1,
                            Assignments = [new Assignment { UserId = 11 }]
                        }
                    ]
                }
            ]
        };

        var result = calculator.Calculate(version);

        Assert.Equal(3, result.TotalOpen);
        Assert.Equal(new RequirementCoverage[]
        {
            new(earlierShiftKey, 1, 1, 1, 0),
            new(earlierShiftKey, 2, 2, 1, 1),
            new(secondShiftKey, 3, 2, 0, 2)
        }, result.Requirements);
    }
}
