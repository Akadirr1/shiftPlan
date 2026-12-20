using System.ComponentModel.DataAnnotations;

namespace ShiftPlan.Api.Dtos;

public sealed record LoginRequest(
    [Required(ErrorMessage = "Kod zorunludur.")] string Code,
    [Required(ErrorMessage = "Parola zorunludur.")] string Password);
