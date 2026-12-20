using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface ITokenService
{
    LoginResponse CreateToken(User user);
}
