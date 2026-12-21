using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShiftPlan.Api.Dtos;
using ShiftPlan.Api.Interfaces;

namespace ShiftPlan.Api.Controllers;

[ApiController]
[Authorize(Roles = "Manager")]
[Route("api/employees")]
public sealed class EmployeesController(
    IEmployeeService employeeService,
    IAvailabilityService availabilityService) : ControllerBase
{
    [HttpGet]
    public Task<IReadOnlyList<EmployeeDto>> GetAll(CancellationToken cancellationToken) =>
        employeeService.GetAllAsync(cancellationToken);

    [HttpPost]
    public async Task<ActionResult<EmployeeDto>> Create(CreateEmployeeRequest request, CancellationToken cancellationToken)
    {
        var employee = await employeeService.CreateAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, employee);
    }

    [HttpPut("{id:int}")]
    public Task<EmployeeDto> Update(int id, UpdateEmployeeRequest request, CancellationToken cancellationToken) =>
        employeeService.UpdateAsync(id, request, cancellationToken);

    [HttpGet("{id:int}/availability")]
    public Task<EmployeeAvailabilityDto> GetAvailability(
        int id,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        CancellationToken cancellationToken) =>
        availabilityService.GetForEmployeeAsync(id, from, to, cancellationToken);
}
