using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;
using ShiftPlan.Api.Models;

namespace ShiftPlan.Api.Services;

public sealed class EmployeeService(
    IEmployeeRepository employeeRepository,
    IDutyRepository dutyRepository,
    IPasswordHasher passwordHasher) : IEmployeeService
{
    public async Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var employees = await employeeRepository.GetAllAsync(cancellationToken);

        return employees
            .Select(employee => ToDto(employee, employee.UserDuties.Select(userDuty => userDuty.Duty)))
            .ToList();
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim();
        var duties = await FindDutiesAsync(request.Duties, cancellationToken);
        if (await employeeRepository.CodeExistsAsync(code, cancellationToken))
        {
            throw new ApiException(
                StatusCodes.Status409Conflict,
                "CODE_EXISTS",
                "Bu çalışan kodu zaten var.",
                fields: new Dictionary<string, string> { ["code"] = "Bu çalışan kodu zaten var." });
        }

        var employee = new User
        {
            Code = code,
            FullName = request.FullName.Trim(),
            PasswordHash = passwordHasher.Hash(request.Password),
            Role = request.Role!.Value,
            CycleStart = request.CycleStart,
            UserDuties = duties.Select(duty => new UserDuty { DutyId = duty.Id }).ToList()
        };
        employeeRepository.Add(employee);
        await employeeRepository.SaveChangesAsync(cancellationToken);

        return ToDto(employee, duties);
    }

    public async Task<EmployeeDto> UpdateAsync(
        int id,
        UpdateEmployeeRequest request,
        CancellationToken cancellationToken = default)
    {
        var employee = await employeeRepository.FindWithDutiesAsync(id, cancellationToken)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "NOT_FOUND", "Çalışan bulunamadı.");
        var duties = await FindDutiesAsync(request.Duties, cancellationToken);

        employee.FullName = request.FullName.Trim();
        employee.IsActive = request.IsActive!.Value;
        employee.CycleStart = request.CycleStart;
        UpdateDuties(employee, duties);
        await employeeRepository.SaveChangesAsync(cancellationToken);

        return ToDto(employee, duties);
    }

    private static void UpdateDuties(User employee, IReadOnlyList<Duty> duties)
    {
        foreach (var userDuty in employee.UserDuties.ToList())
        {
            if (duties.All(duty => duty.Id != userDuty.DutyId))
            {
                employee.UserDuties.Remove(userDuty);
            }
        }

        foreach (var duty in duties)
        {
            if (employee.UserDuties.All(userDuty => userDuty.DutyId != duty.Id))
            {
                employee.UserDuties.Add(new UserDuty { DutyId = duty.Id });
            }
        }
    }

    private async Task<IReadOnlyList<Duty>> FindDutiesAsync(
        IReadOnlyList<string> dutyCodes,
        CancellationToken cancellationToken)
    {
        var allDuties = await dutyRepository.GetAllAsync(cancellationToken);
        var hasUnknownCode = dutyCodes.Any(code => allDuties.All(duty => duty.Code != code));
        if (hasUnknownCode)
        {
            throw new ApiException(
                StatusCodes.Status400BadRequest,
                "VALIDATION",
                "Girdi geçersiz.",
                fields: new Dictionary<string, string> { ["duties"] = "Bilinmeyen görev kodu." });
        }

        return allDuties.Where(duty => dutyCodes.Contains(duty.Code)).ToList();
    }

    private static EmployeeDto ToDto(User employee, IEnumerable<Duty> duties)
    {
        var dutyCodes = duties.Select(duty => duty.Code).Order(StringComparer.Ordinal).ToList();

        return new EmployeeDto(
            employee.Id,
            employee.Code,
            employee.FullName,
            employee.Role,
            employee.IsActive,
            dutyCodes,
            employee.CycleStart);
    }
}
