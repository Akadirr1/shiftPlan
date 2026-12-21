using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Services;

public sealed class EmployeeAvailabilityReader(
    IEmployeeRepository employeeRepository,
    IAvailabilityRepository availabilityRepository,
    IAbsenceRepository absenceRepository) : IEmployeeAvailabilityReader
{
    public async Task<EmployeeAvailability> GetAsync(
        int userId,
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        var employee = await employeeRepository.FindWithDutiesAsync(userId, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "NOT_FOUND", "Çalışan bulunamadı.");
        var availabilities = await availabilityRepository.GetForUserAsync(userId, from, to, cancellationToken);
        var approvedLeaves = await availabilityRepository.GetApprovedLeavesAsync(userId, from, to, cancellationToken);
        var verifiedAbsences = await absenceRepository.GetVerifiedShiftsAsync(userId, from, to, cancellationToken);

        return new EmployeeAvailability(
            employee.Id,
            employee.IsActive,
            employee.UserDuties.Select(userDuty => userDuty.DutyId).ToList(),
            availabilities.Select(availability => new TimeRange(availability.Start, availability.End)).ToList(),
            approvedLeaves)
        {
            VerifiedAbsences = verifiedAbsences
        };
    }
}
