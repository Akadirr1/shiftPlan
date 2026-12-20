using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface ICoverageCalculator
{
    /// <summary>
    /// Shifts, Requirements ve Assignments yüklenmiş planı kaydedilmemiş değişiklikleriyle hesaplar;
    /// veritabanına gitmez.
    /// </summary>
    CoverageResult Calculate(ScheduleVersion version);
}

public record CoverageResult(int TotalOpen, IReadOnlyList<RequirementCoverage> Requirements);

public record RequirementCoverage(Guid ShiftKey, int DutyId, int Required, int Assigned, int Open);
