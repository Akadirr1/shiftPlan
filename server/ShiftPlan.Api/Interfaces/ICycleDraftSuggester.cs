using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface ICycleDraftSuggester
{
    /// <summary>
    /// Taslaktaki boş yerlere iki gün çalışma, iki gün tatil döngüsüne göre çalışan atar.
    /// Haftanın ilk taslağı boşsa vardiyaları önceki haftanın yayımlanmış planından alır. Kaydetmez.
    /// </summary>
    Task FillAsync(ScheduleVersion draft, CancellationToken cancellationToken = default);
}
