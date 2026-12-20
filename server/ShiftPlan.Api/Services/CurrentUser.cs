using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public int UserId
    {
        get
        {
            var userIdText = ReadClaim("sub");
            if (int.TryParse(userIdText, out var userId) && userId > 0)
            {
                return userId;
            }

            throw CreateUnauthorizedException();
        }
    }

    public UserRole Role
    {
        get
        {
            var roleText = ReadClaim("role");
            if (Enum.TryParse<UserRole>(roleText, out var role))
            {
                return role;
            }

            throw CreateUnauthorizedException();
        }
    }

    private string ReadClaim(string claimType)
    {
        var user = httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            throw CreateUnauthorizedException();
        }

        var claim = user.FindFirst(claimType);
        if (claim is null)
        {
            throw CreateUnauthorizedException();
        }

        return claim.Value;
    }

    private static ApiException CreateUnauthorizedException()
    {
        return new ApiException(
            StatusCodes.Status401Unauthorized,
            "UNAUTHORIZED",
            "Giriş yapılmamış veya oturumun süresi dolmuş.");
    }
}
