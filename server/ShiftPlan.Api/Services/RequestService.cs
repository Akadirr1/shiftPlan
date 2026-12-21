using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class RequestService(
    IRequestRepository requestRepository,
    IScheduleRepository scheduleRepository,
    ICurrentUser currentUser) : IRequestService
{
    public async Task<MyRequestDto> CreateLeaveAsync(CreateLeaveRequest request, CancellationToken cancellationToken = default)
    {
        var range = ValidateRange(request);
        var userId = currentUser.UserId;
        if (await requestRepository.HasPendingLeaveAsync(userId, range.Start, range.End, cancellationToken))
        {
            throw DuplicateRequest("Bu tarihler için bekleyen bir izin talebin zaten var.");
        }

        var leave = new Request
        {
            UserId = userId,
            Type = RequestType.Leave,
            Status = RequestStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            Start = range.Start,
            End = range.End
        };
        requestRepository.Add(leave);
        await requestRepository.SaveChangesAsync(cancellationToken);

        return ToMyRequestDto(leave, []);
    }

    public async Task<MyRequestDto> CreateSwapAsync(CreateSwapRequest request, CancellationToken cancellationToken = default)
    {
        var weekStart = request.WeekStart!.Value;
        ValidateWeekStart(weekStart);
        var userId = currentUser.UserId;
        if (request.OtherEmployeeId == userId)
        {
            throw Validation("otherEmployeeId", "Kendi vardiyanla takas yapamazsın.");
        }

        var published = await scheduleRepository.GetLatestPublishedAsync(weekStart, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "NOT_FOUND", "Bu hafta henüz yayımlanmadı.");
        var myShift = published.Shifts.SingleOrDefault(shift => shift.ShiftKey == request.MyShiftKey)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "NOT_FOUND", "Vardiya bulunamadı.");
        if (!IsAssigned(myShift, userId))
        {
            throw new ApiException(StatusCodes.Status403Forbidden, "FORBIDDEN", "Yalnızca kendi vardiyan için takas isteyebilirsin.");
        }

        var otherShift = published.Shifts.SingleOrDefault(shift => shift.ShiftKey == request.OtherShiftKey);
        if (otherShift is null || otherShift == myShift || !IsAssigned(otherShift, request.OtherEmployeeId!.Value))
        {
            throw Validation("otherShiftKey", "Seçilen vardiya bu çalışana ait değil.");
        }

        var otherEmployee = await scheduleRepository.FindUserAsync(request.OtherEmployeeId!.Value, cancellationToken);
        if (!otherEmployee!.IsActive)
        {
            throw Validation("otherEmployeeId", "Çalışan pasif.");
        }

        var swap = new Request
        {
            UserId = userId,
            Type = RequestType.Swap,
            Status = RequestStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            WeekStart = weekStart,
            MyShiftKey = myShift.ShiftKey,
            OtherUserId = otherEmployee.Id,
            OtherUser = otherEmployee,
            OtherShiftKey = otherShift.ShiftKey
        };
        if (await requestRepository.HasPendingSwapAsync(swap, cancellationToken))
        {
            throw DuplicateRequest("Bu takas için bekleyen bir talep zaten var.");
        }

        requestRepository.Add(swap);
        await requestRepository.SaveChangesAsync(cancellationToken);

        return ToMyRequestDto(swap, [myShift, otherShift]);
    }

    public async Task<IReadOnlyList<SwapOptionDto>> GetSwapOptionsAsync(
        DateOnly weekStart,
        CancellationToken cancellationToken = default)
    {
        ValidateWeekStart(weekStart);
        var published = await scheduleRepository.GetLatestPublishedAsync(weekStart, cancellationToken);
        if (published is null)
        {
            return [];
        }

        var options = new List<SwapOptionDto>();
        var otherShifts = published.Shifts.Where(shift => !IsAssigned(shift, currentUser.UserId));
        foreach (var shift in otherShifts)
        {
            foreach (var requirement in shift.Requirements)
            {
                foreach (var assignment in requirement.Assignments.Where(assignment => assignment.User.IsActive))
                {
                    options.Add(new SwapOptionDto(shift.ShiftKey, assignment.UserId, assignment.User.Code,
                        shift.Start, shift.End, shift.ShiftType, requirement.Duty.Code));
                }
            }
        }

        return options.OrderBy(option => option.Start)
            .ThenBy(option => option.EmployeeCode, StringComparer.Ordinal)
            .ToList();
    }

    public async Task<IReadOnlyList<MyRequestDto>> GetMineAsync(CancellationToken cancellationToken = default)
    {
        var requests = await requestRepository.GetForUserAsync(currentUser.UserId, cancellationToken);
        var shifts = await GetSwapShiftsAsync(requests, cancellationToken);

        return requests.Select(request => ToMyRequestDto(request, shifts)).ToList();
    }

    public async Task<IReadOnlyList<ManagerRequestDto>> GetAllAsync(
        RequestStatus? status,
        CancellationToken cancellationToken = default)
    {
        var requests = await requestRepository.GetAllAsync(status, cancellationToken);
        var shifts = await GetSwapShiftsAsync(requests, cancellationToken);

        return requests.Select(request => ToManagerRequestDto(request, shifts)).ToList();
    }

    private async Task<IReadOnlyList<Shift>> GetSwapShiftsAsync(
        IReadOnlyList<Request> requests,
        CancellationToken cancellationToken)
    {
        var shiftKeys = new HashSet<Guid>();
        foreach (var swap in requests.Where(request => request.Type == RequestType.Swap))
        {
            shiftKeys.Add(swap.MyShiftKey!.Value);
            shiftKeys.Add(swap.OtherShiftKey!.Value);
        }

        if (shiftKeys.Count == 0)
        {
            return [];
        }

        return await requestRepository.GetPublishedShiftsAsync(shiftKeys.ToList(), cancellationToken);
    }

    private static MyRequestDto ToMyRequestDto(Request request, IReadOnlyList<Shift> shifts)
    {
        DecisionDto? decision = null;
        if (request.DecidedAt is DateTime decidedAt)
        {
            decision = new DecisionDto(AsUtc(decidedAt), request.DecisionReason!);
        }

        return new MyRequestDto(request.Id, request.Type, request.Status, AsUtc(request.CreatedAt),
            request.Start, request.End, ToSwapDto(request, shifts), decision);
    }

    private static ManagerRequestDto ToManagerRequestDto(Request request, IReadOnlyList<Shift> shifts)
    {
        ManagerDecisionDto? decision = null;
        if (request.DecidedAt is DateTime decidedAt)
        {
            decision = new ManagerDecisionDto(AsUtc(decidedAt), request.DecisionReason!, request.DecidedBy!.Code);
        }

        return new ManagerRequestDto(request.Id, request.Version, request.Type, request.Status, AsUtc(request.CreatedAt),
            request.UserId, request.User.Code, request.User.FullName,
            request.Start, request.End, ToSwapDto(request, shifts), decision);
    }

    private static SwapDto? ToSwapDto(Request request, IReadOnlyList<Shift> shifts)
    {
        if (request.Type != RequestType.Swap)
        {
            return null;
        }

        return new SwapDto(
            request.WeekStart!.Value,
            FindAssignedShift(shifts, request.MyShiftKey!.Value, request.UserId),
            request.OtherUser!.Code,
            FindAssignedShift(shifts, request.OtherShiftKey!.Value, request.OtherUserId!.Value));
    }

    // Takas onaylanınca vardiyalar el değiştirir. Talepte eski hâli görünsün diye kişinin o vardiyada olduğu son sürüme bakılır.
    private static MyShiftDto? FindAssignedShift(IReadOnlyList<Shift> shifts, Guid shiftKey, int employeeId)
    {
        var shift = shifts.FirstOrDefault(shift => shift.ShiftKey == shiftKey && IsAssigned(shift, employeeId));
        if (shift is null)
        {
            return null;
        }

        var requirement = shift.Requirements.First(requirement =>
            requirement.Assignments.Any(assignment => assignment.UserId == employeeId));
        return new MyShiftDto(shift.ShiftKey, shift.Start, shift.End, shift.ShiftType, requirement.Duty.Code);
    }

    private static bool IsAssigned(Shift shift, int employeeId) =>
        shift.Requirements.Any(requirement =>
            requirement.Assignments.Any(assignment => assignment.UserId == employeeId));

    private static TimeRange ValidateRange(CreateLeaveRequest request)
    {
        var start = request.Start!.Value;
        var end = request.End!.Value;
        if (start.Kind != DateTimeKind.Unspecified)
        {
            throw Validation("start", "Başlangıç saat dilimi olmadan girilmelidir.");
        }

        if (end.Kind != DateTimeKind.Unspecified)
        {
            throw Validation("end", "Bitiş saat dilimi olmadan girilmelidir.");
        }

        if (end <= start)
        {
            throw Validation("end", "Bitiş başlangıçtan sonra olmalıdır.");
        }

        return new TimeRange(start, end);
    }

    private static void ValidateWeekStart(DateOnly weekStart)
    {
        if (weekStart.DayOfWeek != DayOfWeek.Monday)
        {
            throw Validation("weekStart", "Hafta başlangıcı pazartesi olmalıdır.");
        }
    }

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static ApiException Validation(string field, string message) =>
        new(StatusCodes.Status400BadRequest, "VALIDATION", "Girdi geçersiz.", new Dictionary<string, string> { [field] = message });

    private static ApiException DuplicateRequest(string message) =>
        new(StatusCodes.Status409Conflict, "DUPLICATE_REQUEST", message);
}
