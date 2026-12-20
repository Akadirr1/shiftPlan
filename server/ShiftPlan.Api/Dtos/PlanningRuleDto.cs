using System.ComponentModel.DataAnnotations;

namespace ShiftPlan.Api.Dtos;

/// <summary>
/// PeriodEnd hariçtir.
/// </summary>
public sealed record PlanningRuleDto(
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    [Range(1, 168, ErrorMessage = "Haftalık hedef 1 ile 168 saat arasında olmalıdır.")]
    int WeeklyTargetHours,
    [Range(1, 168, ErrorMessage = "Haftalık üst sınır 1 ile 168 saat arasında olmalıdır.")]
    int? WeeklyMaxHours);
