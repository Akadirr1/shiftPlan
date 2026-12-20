using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Interfaces;

public interface IScheduleRevisionService
{
    /// <summary>
    /// Haftanın son yayımlanmış sürümünü vardiya, gereksinim ve atamalarıyla kopyalar; ShiftKey değerleri korunur.
    /// Version bir artar, Status Published ve PublishedById userId olur.
    /// Bağlama ekler, SaveChanges çağırmaz; çağıran tüm değişiklikleri tek SaveChanges ile kaydeder.
    /// </summary>
    Task<ScheduleVersion> CreateRevisionAsync(
        DateOnly weekStart,
        int userId,
        CancellationToken cancellationToken = default);
}
