using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Services;

public sealed class AuthService(
    IAuthRepository authRepository,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    ICurrentUser currentUser) : IAuthService
{
    // Kod bulunamasa da parola doğrulaması yapılır. Böylece cevap süresinden kodun var olup olmadığı anlaşılmaz.
    private static readonly string FakePasswordHash = new PasswordHasher().Hash("shiftplan-fake-password");

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        var user = await authRepository.FindByCodeAsync(request.Code, cancellationToken);

        var passwordHash = FakePasswordHash;
        if (user is not null && !string.IsNullOrWhiteSpace(user.PasswordHash))
        {
            passwordHash = user.PasswordHash;
        }

        var isPasswordCorrect = passwordHasher.Verify(request.Password, passwordHash);
        var canLogin = user is not null
            && user.IsActive
            && passwordHash != FakePasswordHash
            && isPasswordCorrect;

        if (!canLogin)
        {
            throw new ApiException(StatusCodes.Status401Unauthorized, "INVALID_CREDENTIALS", "Kod veya parola hatalı.");
        }

        return tokenService.CreateToken(user!);
    }

    public async Task<MeResponse> GetMeAsync(CancellationToken cancellationToken = default)
    {
        var user = await authRepository.FindByIdWithDutiesAsync(currentUser.UserId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            throw new ApiException(StatusCodes.Status401Unauthorized, "UNAUTHORIZED", "Giriş yapılmamış veya oturumun süresi dolmuş.");
        }

        var dutyCodes = user.UserDuties
            .Select(userDuty => userDuty.Duty.Code)
            .Order(StringComparer.Ordinal)
            .ToList();

        return new MeResponse(user.Id, user.Code, user.FullName, user.Role, dutyCodes);
    }
}
