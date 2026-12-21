using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Repositories;

public sealed class AvailabilityRepository(DataContext context) : IAvailabilityRepository
{
    public async Task<IReadOnlyList<Availability>> GetForUserAsync(
        int userId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default) =>
        await context.Availabilities.AsNoTracking()
            .Where(availability => availability.UserId == userId && availability.Start < to && availability.End > from)
            .OrderBy(availability => availability.Start)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TimeRange>> GetApprovedLeavesAsync(
        int userId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default) =>
        await context.Requests.AsNoTracking()
            .Where(request => request.UserId == userId
                && request.Type == RequestType.Leave
                && request.Status == RequestStatus.Approved
                && request.Start < to && request.End > from)
            .OrderBy(request => request.Start)
            .Select(request => new TimeRange(request.Start!.Value, request.End!.Value))
            .ToListAsync(cancellationToken);

    public Task<bool> OverlapsAsync(
        int userId,
        DateTime start,
        DateTime end,
        CancellationToken cancellationToken = default) =>
        context.Availabilities.AnyAsync(
            availability => availability.UserId == userId && availability.Start < end && availability.End > start,
            cancellationToken);

    public Task<Availability?> FindForUserAsync(int id, int userId, CancellationToken cancellationToken = default) =>
        context.Availabilities.SingleOrDefaultAsync(
            availability => availability.Id == id && availability.UserId == userId,
            cancellationToken);

    public void Add(Availability availability) => context.Availabilities.Add(availability);
    public void Remove(Availability availability) => context.Availabilities.Remove(availability);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
