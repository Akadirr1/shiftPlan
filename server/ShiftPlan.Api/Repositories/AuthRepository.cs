using Microsoft.EntityFrameworkCore;
using ShiftPlan.Api.Data;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Repositories;

public sealed class AuthRepository(DataContext context) : IAuthRepository
{
    public Task<User?> FindByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        context.Users.AsNoTracking().SingleOrDefaultAsync(user => user.Code == code, cancellationToken);

    public Task<User?> FindByIdWithDutiesAsync(int id, CancellationToken cancellationToken = default) =>
        context.Users.AsNoTracking()
            .Include(user => user.UserDuties).ThenInclude(userDuty => userDuty.Duty)
            .SingleOrDefaultAsync(user => user.Id == id, cancellationToken);
}
