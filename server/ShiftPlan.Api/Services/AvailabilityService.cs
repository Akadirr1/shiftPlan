using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class AvailabilityService(
    IAvailabilityRepository availabilityRepository,
    IEmployeeRepository employeeRepository,
    ICurrentUser currentUser) : IAvailabilityService
{
    public async Task<IReadOnlyList<AvailabilityDto>> GetMineAsync(
        DateOnly? from,
        DateOnly? to,
        CancellationToken cancellationToken = default)
    {
        var period = ValidatePeriod(from, to);
        var availabilities = await availabilityRepository.GetForUserAsync(
            currentUser.UserId, period.Start, period.End, cancellationToken);

        return availabilities.Select(ToDto).ToList();
    }

    public async Task<AvailabilityDto> CreateMineAsync(
        CreateAvailabilityRequest request,
        CancellationToken cancellationToken = default)
    {
        var range = ValidateRange(request);
        var userId = currentUser.UserId;
        if (await availabilityRepository.OverlapsAsync(userId, range.Start, range.End, cancellationToken))
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "AVAILABILITY_OVERLAP",
                "Bu saatler var olan bir müsaitlik kaydıyla çakışıyor.");
        }

        var availability = new Availability { UserId = userId, Start = range.Start, End = range.End };
        availabilityRepository.Add(availability);
        await availabilityRepository.SaveChangesAsync(cancellationToken);

        return ToDto(availability);
    }

    public async Task DeleteMineAsync(int id, CancellationToken cancellationToken = default)
    {
        var availability = await availabilityRepository.FindForUserAsync(id, currentUser.UserId, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "NOT_FOUND", "Müsaitlik kaydı bulunamadı.");
        availabilityRepository.Remove(availability);
        await availabilityRepository.SaveChangesAsync(cancellationToken);
    }

    public async Task<EmployeeAvailabilityDto> GetForEmployeeAsync(
        int employeeId,
        DateOnly? from,
        DateOnly? to,
        CancellationToken cancellationToken = default)
    {
        var period = ValidatePeriod(from, to);
        if (!await employeeRepository.ExistsAsync(employeeId, cancellationToken))
        {
            throw new ApiException(StatusCodes.Status404NotFound, "NOT_FOUND", "Çalışan bulunamadı.");
        }

        var availabilities = await availabilityRepository.GetForUserAsync(
            employeeId, period.Start, period.End, cancellationToken);
        var approvedLeaves = await availabilityRepository.GetApprovedLeavesAsync(
            employeeId, period.Start, period.End, cancellationToken);

        return new EmployeeAvailabilityDto(
            availabilities.Select(ToDto).ToList(),
            approvedLeaves.Select(leave => new ApprovedLeaveDto(leave.Start, leave.End)).ToList());
    }

    private static TimeRange ValidatePeriod(DateOnly? from, DateOnly? to)
    {
        var fields = new Dictionary<string, string>();
        if (from is null)
        {
            fields["from"] = "Başlangıç tarihi zorunludur.";
        }

        if (to is null)
        {
            fields["to"] = "Bitiş tarihi zorunludur.";
        }
        else if (to <= from)
        {
            fields["to"] = "Bitiş tarihi başlangıçtan sonra olmalıdır.";
        }

        ThrowIfInvalid(fields);
        return new TimeRange(from!.Value.ToDateTime(TimeOnly.MinValue), to!.Value.ToDateTime(TimeOnly.MinValue));
    }

    private static TimeRange ValidateRange(CreateAvailabilityRequest request)
    {
        var start = request.Start!.Value;
        var end = request.End!.Value;
        var fields = new Dictionary<string, string>();
        if (start.Kind != DateTimeKind.Unspecified)
        {
            fields["start"] = "Başlangıç saat dilimi olmadan girilmelidir.";
        }

        if (end.Kind != DateTimeKind.Unspecified)
        {
            fields["end"] = "Bitiş saat dilimi olmadan girilmelidir.";
        }
        else if (end <= start)
        {
            fields["end"] = "Bitiş başlangıçtan sonra olmalıdır.";
        }

        ThrowIfInvalid(fields);
        return new TimeRange(start, end);
    }

    private static void ThrowIfInvalid(Dictionary<string, string> fields)
    {
        if (fields.Count > 0)
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "VALIDATION", "Girdi geçersiz.", fields);
        }
    }

    private static AvailabilityDto ToDto(Availability availability) =>
        new(availability.Id, availability.Start, availability.End);
}
