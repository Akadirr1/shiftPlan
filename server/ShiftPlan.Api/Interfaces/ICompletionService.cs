using ShiftPlan.Api.Dtos;

namespace ShiftPlan.Api.Interfaces;

public interface ICompletionService
{
    Task<CompletionSuggestionsDto> GetSuggestionsAsync(int employeeId, DateOnly? weekStart, CancellationToken cancellationToken = default);
}
