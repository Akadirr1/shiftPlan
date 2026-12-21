using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Dtos;

public enum CompletionPosition
{
    Before,
    After
}

public sealed record CompletionSuggestionsDto(
    double PlannedHours,
    double TargetHours,
    double MissingHours,
    IReadOnlyList<CompletionSuggestionDto> Suggestions);

public sealed record CompletionSuggestionDto(
    int ShiftId,
    DateTime Start,
    DateTime End,
    ShiftType ShiftType,
    string Duty,
    CompletionPosition Position,
    double ExpectedHours,
    string Reason);
