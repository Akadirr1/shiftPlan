using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Repositories;

public sealed class DutyRepository(DataContext context) : IDutyRepository
{
    public async Task<IReadOnlyList<Duty>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await context.Duties.AsNoTracking().OrderBy(duty => duty.Code).ToListAsync(cancellationToken);

    public Task<Duty?> FindByIdAsync(int id, CancellationToken cancellationToken = default) =>
        context.Duties.AsNoTracking().SingleOrDefaultAsync(duty => duty.Id == id, cancellationToken);

    public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default) =>
        context.Duties.AnyAsync(duty => duty.Code == code, cancellationToken);

    public void Add(Duty duty) => context.Duties.Add(duty);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
