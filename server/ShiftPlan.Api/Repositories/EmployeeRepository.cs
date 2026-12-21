using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Repositories;

public sealed class EmployeeRepository(DataContext context) : IEmployeeRepository
{
    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await context.Users.AsNoTracking()
            .Include(user => user.UserDuties).ThenInclude(userDuty => userDuty.Duty)
            .OrderBy(user => user.Code)
            .ToListAsync(cancellationToken);

    public Task<User?> FindWithDutiesAsync(int id, CancellationToken cancellationToken = default) =>
        context.Users
            .Include(user => user.UserDuties)
            .SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(int id, CancellationToken cancellationToken = default) =>
        context.Users.AnyAsync(user => user.Id == id, cancellationToken);

    public Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default) =>
        context.Users.AnyAsync(user => user.Code == code, cancellationToken);

    public void Add(User user) => context.Users.Add(user);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);
}
