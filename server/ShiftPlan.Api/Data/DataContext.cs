using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Data;

public class DataContext(DbContextOptions<DataContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Duty> Duties => Set<Duty>();
    public DbSet<UserDuty> UserDuties => Set<UserDuty>();
    public DbSet<Availability> Availabilities => Set<Availability>();
    public DbSet<PlanningRule> PlanningRules => Set<PlanningRule>();
    public DbSet<ScheduleVersion> ScheduleVersions => Set<ScheduleVersion>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<ShiftRequirement> ShiftRequirements => Set<ShiftRequirement>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Request> Requests => Set<Request>();
    public DbSet<Absence> Absences => Set<Absence>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(x => x.Code).IsUnique();
            entity.Property(x => x.Role).HasConversion<string>();
        });

        modelBuilder.Entity<Duty>(entity =>
        {
            entity.HasIndex(x => x.Code).IsUnique();
        });

        modelBuilder.Entity<UserDuty>(entity =>
        {
            entity.HasKey(x => new { x.UserId, x.DutyId });

            entity.HasOne(x => x.User)
                .WithMany(x => x.UserDuties)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Duty)
                .WithMany(x => x.UserDuties)
                .HasForeignKey(x => x.DutyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Availability>(entity =>
        {
            entity.HasOne(x => x.User)
                .WithMany(x => x.Availabilities)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.UserId, x.Start });
        });

        modelBuilder.Entity<ScheduleVersion>(entity =>
        {
            entity.Property(x => x.Status).HasConversion<string>();
            entity.HasIndex(x => new { x.WeekStart, x.Version }).IsUnique();

            entity.HasOne(x => x.PublishedBy)
                .WithMany()
                .HasForeignKey(x => x.PublishedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Shift>(entity =>
        {
            entity.Property(x => x.ShiftType).HasConversion<string>();
            entity.HasIndex(x => new { x.ScheduleVersionId, x.ShiftKey }).IsUnique();

            entity.HasOne(x => x.ScheduleVersion)
                .WithMany(x => x.Shifts)
                .HasForeignKey(x => x.ScheduleVersionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ShiftRequirement>(entity =>
        {
            entity.HasIndex(x => new { x.ShiftId, x.DutyId }).IsUnique();

            entity.HasOne(x => x.Shift)
                .WithMany(x => x.Requirements)
                .HasForeignKey(x => x.ShiftId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Duty)
                .WithMany(x => x.ShiftRequirements)
                .HasForeignKey(x => x.DutyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Assignment>(entity =>
        {
            entity.HasIndex(x => new { x.ShiftRequirementId, x.UserId }).IsUnique();

            entity.HasOne(x => x.ShiftRequirement)
                .WithMany(x => x.Assignments)
                .HasForeignKey(x => x.ShiftRequirementId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.User)
                .WithMany(x => x.Assignments)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Request>(entity =>
        {
            entity.Property(x => x.Type).HasConversion<string>();
            entity.Property(x => x.Status).HasConversion<string>();

            entity.HasOne(x => x.User)
                .WithMany(x => x.Requests)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.OtherUser)
                .WithMany()
                .HasForeignKey(x => x.OtherUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.DecidedBy)
                .WithMany()
                .HasForeignKey(x => x.DecidedById)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.Status, x.CreatedAt });
            entity.HasIndex(x => new { x.UserId, x.CreatedAt });
        });

        modelBuilder.Entity<Absence>(entity =>
        {
            entity.Property(x => x.Status).HasConversion<string>();

            entity.HasOne(x => x.User)
                .WithMany(x => x.Absences)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.VerifiedBy)
                .WithMany()
                .HasForeignKey(x => x.VerifiedById)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.UserId, x.WeekStart, x.ShiftKey });
        });

        modelBuilder.Entity<Notification>(entity =>
        {
            entity.Property(x => x.Kind).HasConversion<string>();

            entity.HasOne(x => x.User)
                .WithMany(x => x.Notifications)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.UserId, x.CreatedAt });
        });
    }
}
