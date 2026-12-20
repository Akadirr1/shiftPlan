namespace ShiftPlan.Api.Interfaces;

/// <summary>
/// Saat dilimi taşımayan yerel aralıkta başlangıç dahil, bitiş hariçtir.
/// </summary>
public record TimeRange(DateTime Start, DateTime End);
