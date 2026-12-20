using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Data;

public static class DbSeeder
{
    public static void Seed(DataContext context, IPasswordHasher hasher)
    {
        if (context.Users.Any())
        {
            return;
        }

        var dutyA = new Duty { Code = "A", Name = "Giriş kontrol" };
        var dutyB = new Duty { Code = "B", Name = "Devriye" };

        var cyclePrimary = new DateOnly(2026, 12, 20);
        var cycleSecondary = new DateOnly(2026, 12, 22);

        var manager = new User
        {
            Code = "Y001",
            FullName = "Ayşe Yılmaz",
            Role = UserRole.Manager,
            IsActive = true
        };

        var g001 = new User
        {
            Code = "G001",
            FullName = "Deniz Kaya",
            Role = UserRole.Employee,
            IsActive = true,
            CycleStart = cyclePrimary,
            UserDuties = [new UserDuty { Duty = dutyA }]
        };

        var g002 = new User
        {
            Code = "G002",
            FullName = "Emre Çelik",
            Role = UserRole.Employee,
            IsActive = true,
            CycleStart = cyclePrimary,
            UserDuties = [new UserDuty { Duty = dutyA }, new UserDuty { Duty = dutyB }]
        };

        var g003 = new User
        {
            Code = "G003",
            FullName = "Mert Aksoy",
            Role = UserRole.Employee,
            IsActive = true,
            CycleStart = cyclePrimary,
            UserDuties = [new UserDuty { Duty = dutyA }, new UserDuty { Duty = dutyB }]
        };

        var g004 = new User
        {
            Code = "G004",
            FullName = "Zeynep Arslan",
            Role = UserRole.Employee,
            IsActive = true,
            CycleStart = cycleSecondary,
            UserDuties = [new UserDuty { Duty = dutyA }]
        };

        var g005 = new User
        {
            Code = "G005",
            FullName = "Selin Demir",
            Role = UserRole.Employee,
            IsActive = true,
            CycleStart = cyclePrimary,
            UserDuties = [new UserDuty { Duty = dutyB }]
        };

        var g006 = new User
        {
            Code = "G006",
            FullName = "Burak Şahin",
            Role = UserRole.Employee,
            IsActive = true,
            CycleStart = cyclePrimary,
            UserDuties = [new UserDuty { Duty = dutyA }, new UserDuty { Duty = dutyB }]
        };

        var g007 = new User
        {
            Code = "G007",
            FullName = "Elif Yıldız",
            Role = UserRole.Employee,
            IsActive = true,
            CycleStart = cycleSecondary,
            UserDuties = [new UserDuty { Duty = dutyA }]
        };

        var g008 = new User
        {
            Code = "G008",
            FullName = "Kaan Öztürk",
            Role = UserRole.Employee,
            IsActive = true,
            CycleStart = cyclePrimary,
            UserDuties = [new UserDuty { Duty = dutyB }]
        };

        var planningRule = new PlanningRule
        {
            PeriodStart = new DateOnly(2026, 12, 14),
            PeriodEnd = new DateOnly(2027, 1, 11),
            WeeklyTargetHours = 45,
            WeeklyMaxHours = 48
        };

        context.Duties.AddRange(dutyA, dutyB);
        User[] users = [manager, g001, g002, g003, g004, g005, g006, g007, g008];
        foreach (var user in users)
        {
            user.PasswordHash = hasher.Hash("Parola123!");
        }
        context.Users.AddRange(users);
        context.PlanningRules.Add(planningRule);

        context.SaveChanges();
    }
}
