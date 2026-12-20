using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Models;
using ShiftPlan.Api.Services;

namespace ShiftPlan.Tests;

public class DbSeederTests
{
    [Fact]
    public void Seed_OnEmptyDatabase_CreatesExpectedUsersDutiesPlanningRuleAndSkills()
    {
        using var database = new SqliteTestDatabase();
        using (var context = database.CreateContext())
        {
            DbSeeder.Seed(context, new PasswordHasher());
        }

        using var verificationContext = database.CreateContext();
        var users = verificationContext.Users.ToList();
        var manager = Assert.Single(users, user => user.Role == UserRole.Manager);
        Assert.Equal("Y001", manager.Code);
        Assert.Equal(8, users.Count(user => user.Role == UserRole.Employee));
        Assert.Equal(9, users.Count);
        var hasher = new PasswordHasher();
        Assert.All(users, user =>
        {
            Assert.False(string.IsNullOrWhiteSpace(user.PasswordHash));
            Assert.NotEqual("Parola123!", user.PasswordHash);
            Assert.StartsWith("$argon2id$v=19$m=65536,t=3,p=1$", user.PasswordHash);
            Assert.True(hasher.Verify("Parola123!", user.PasswordHash!));
        });
        Assert.Equal(users.Count, users.Select(user => user.PasswordHash).Distinct().Count());

        Assert.Equal(["A", "B"], verificationContext.Duties
            .OrderBy(duty => duty.Code)
            .Select(duty => duty.Code)
            .ToArray());

        var planningRule = Assert.Single(verificationContext.PlanningRules);
        Assert.Equal(45, planningRule.WeeklyTargetHours);
        Assert.Equal(48, planningRule.WeeklyMaxHours);

        var g005 = verificationContext.Users
            .Include(user => user.UserDuties)
            .ThenInclude(userDuty => userDuty.Duty)
            .Single(user => user.Code == "G005");
        Assert.Equal("B", Assert.Single(g005.UserDuties).Duty.Code);
    }

    [Fact]
    public void Seed_WhenCalledAgainInNewContext_DoesNotAddRecords()
    {
        using var database = new SqliteTestDatabase();
        int[] userIds;
        int[] dutyIds;
        int[] planningRuleIds;
        (int UserId, int DutyId)[] userDutyKeys;

        using (var context = database.CreateContext())
        {
            DbSeeder.Seed(context, new PasswordHasher());
            userIds = context.Users.OrderBy(user => user.Id).Select(user => user.Id).ToArray();
            dutyIds = context.Duties.OrderBy(duty => duty.Id).Select(duty => duty.Id).ToArray();
            planningRuleIds = context.PlanningRules.OrderBy(rule => rule.Id).Select(rule => rule.Id).ToArray();
            userDutyKeys = context.UserDuties.OrderBy(skill => skill.UserId).ThenBy(skill => skill.DutyId)
                .AsEnumerable().Select(skill => (skill.UserId, skill.DutyId)).ToArray();
        }

        using (var context = database.CreateContext())
        {
            DbSeeder.Seed(context, new PasswordHasher());
        }

        using var verificationContext = database.CreateContext();
        Assert.Equal(userIds, verificationContext.Users.OrderBy(user => user.Id).Select(user => user.Id).ToArray());
        Assert.Equal(dutyIds, verificationContext.Duties.OrderBy(duty => duty.Id).Select(duty => duty.Id).ToArray());
        Assert.Equal(planningRuleIds, verificationContext.PlanningRules.OrderBy(rule => rule.Id).Select(rule => rule.Id).ToArray());
        Assert.Equal(userDutyKeys, verificationContext.UserDuties.OrderBy(skill => skill.UserId).ThenBy(skill => skill.DutyId)
            .AsEnumerable().Select(skill => (skill.UserId, skill.DutyId)).ToArray());
    }
}
