using HealthcareManagement.Application.DTOs.Employee;
using HealthcareManagement.Application.DTOs.Patient;
using HealthcareManagement.Application.Exceptions;
using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Application.Validators;
using HealthcareManagement.Domain.Entities;
using HealthcareManagement.Domain.Enums;

namespace HealthcareManagement.Application.Services;

public class EmployeeService : IEmployeeService
{
    private readonly IEmployeeRepository _employeeRepository;

    public EmployeeService(IEmployeeRepository employeeRepository)
    {
        _employeeRepository = employeeRepository;
    }

    public async Task<PagedResultDto<EmployeeResponseDto>> GetEmployeesAsync(
        int page = 1,
        int pageSize = 10,
        string? search = null,
        int? departmentId = null,
        EmploymentStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 50);

        var (items, totalCount) = await _employeeRepository.GetPagedAsync(
            safePage,
            safePageSize,
            search?.Trim(),
            departmentId,
            status,
            cancellationToken);

        return new PagedResultDto<EmployeeResponseDto>
        {
            Items = items.Select(MapToResponse).ToList(),
            TotalCount = totalCount,
            Page = safePage,
            PageSize = safePageSize
        };
    }

    public async Task<EmployeeResponseDto> GetEmployeeByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var employee = await _employeeRepository.GetByIdWithDepartmentAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Employee with ID {id} was not found.");

        return MapToResponse(employee);
    }

    public async Task<EmployeeResponseDto> CreateEmployeeAsync(CreateEmployeeDto dto, CancellationToken cancellationToken = default)
    {
        EmployeeValidator.Validate(dto);

        var normalizedCode = dto.EmployeeCode.Trim().ToUpperInvariant();
        var normalizedFirst = dto.FirstName.Trim();
        var normalizedLast = dto.LastName.Trim();
        var normalizedEmail = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim().ToLowerInvariant();
        var normalizedPhone = dto.Phone.Trim();

        await ValidateBusinessConstraintsAsync(
            normalizedCode,
            normalizedFirst,
            normalizedLast,
            normalizedPhone,
            normalizedEmail,
            dto.DateOfJoining,
            dto.DepartmentId,
            dto.UserId,
            excludeEmployeeId: null,
            cancellationToken);

        var employee = new Employee
        {
            EmployeeCode = normalizedCode,
            FirstName = normalizedFirst,
            LastName = normalizedLast,
            Email = normalizedEmail,
            Phone = normalizedPhone,
            Designation = dto.Designation.Trim(),
            DepartmentId = dto.DepartmentId,
            Shift = dto.Shift,
            MonthlyGrossSalary = dto.MonthlyGrossSalary,
            DateOfJoining = dto.DateOfJoining,
            EmploymentStatus = dto.EmploymentStatus,
            UserId = dto.UserId
        };

        await _employeeRepository.AddAsync(employee, cancellationToken);

        var created = await _employeeRepository.GetByIdWithDepartmentAsync(employee.Id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to load created employee.");

        return MapToResponse(created);
    }

    public async Task<EmployeeResponseDto> UpdateEmployeeAsync(int id, UpdateEmployeeDto dto, CancellationToken cancellationToken = default)
    {
        EmployeeValidator.Validate(dto);

        var employee = await _employeeRepository.GetByIdWithDepartmentAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Employee with ID {id} was not found.");

        var normalizedCode = dto.EmployeeCode.Trim().ToUpperInvariant();
        var normalizedFirst = dto.FirstName.Trim();
        var normalizedLast = dto.LastName.Trim();
        var normalizedEmail = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim().ToLowerInvariant();
        var normalizedPhone = dto.Phone.Trim();

        await ValidateBusinessConstraintsAsync(
            normalizedCode,
            normalizedFirst,
            normalizedLast,
            normalizedPhone,
            normalizedEmail,
            dto.DateOfJoining,
            dto.DepartmentId,
            dto.UserId,
            excludeEmployeeId: id,
            cancellationToken);

        employee.EmployeeCode = normalizedCode;
        employee.FirstName = normalizedFirst;
        employee.LastName = normalizedLast;
        employee.Email = normalizedEmail;
        employee.Phone = normalizedPhone;
        employee.Designation = dto.Designation.Trim();
        employee.DepartmentId = dto.DepartmentId;
        employee.Shift = dto.Shift;
        employee.MonthlyGrossSalary = dto.MonthlyGrossSalary;
        employee.DateOfJoining = dto.DateOfJoining;
        employee.EmploymentStatus = dto.EmploymentStatus;
        employee.UserId = dto.UserId;

        await _employeeRepository.UpdateAsync(employee, cancellationToken);

        var updated = await _employeeRepository.GetByIdWithDepartmentAsync(employee.Id, cancellationToken)
            ?? throw new InvalidOperationException("Failed to reload updated employee.");

        return MapToResponse(updated);
    }

    public async Task<EmployeeResponseDto> UpdateEmployeeStatusAsync(
        int id,
        UpdateEmployeeStatusDto dto,
        CancellationToken cancellationToken = default)
    {
        EmployeeValidator.ValidateStatus(dto.EmploymentStatus);

        var employee = await _employeeRepository.GetByIdWithDepartmentAsync(id, cancellationToken)
            ?? throw new NotFoundException($"Employee with ID {id} was not found.");

        employee.EmploymentStatus = dto.EmploymentStatus;
        await _employeeRepository.UpdateAsync(employee, cancellationToken);

        return MapToResponse(employee);
    }

    public async Task<List<DepartmentDto>> GetDepartmentsAsync(CancellationToken cancellationToken = default)
    {
        var departments = await _employeeRepository.GetActiveDepartmentsAsync(cancellationToken);
        return departments.Select(d => new DepartmentDto
        {
            Id = d.Id,
            Name = d.Name,
            Description = d.Description,
            IsActive = d.IsActive
        }).ToList();
    }

    private async Task ValidateBusinessConstraintsAsync(
        string employeeCode,
        string firstName,
        string lastName,
        string phone,
        string? email,
        DateOnly dateOfJoining,
        int departmentId,
        int? userId,
        int? excludeEmployeeId,
        CancellationToken cancellationToken)
    {
        if (!await _employeeRepository.DepartmentExistsAndActiveAsync(departmentId, cancellationToken))
        {
            throw new ValidationException("Department validation failed.", new Dictionary<string, string[]>
            {
                ["DepartmentId"] = [$"Department with ID {departmentId} does not exist or is inactive."]
            });
        }

        if (await _employeeRepository.ExistsByEmployeeCodeAsync(employeeCode, excludeEmployeeId, cancellationToken))
        {
            throw new ConflictException($"An employee with code '{employeeCode}' already exists.");
        }

        if (!string.IsNullOrWhiteSpace(email) &&
            await _employeeRepository.ExistsByEmailAsync(email, excludeEmployeeId, cancellationToken))
        {
            throw new ConflictException($"An employee with email '{email}' already exists.");
        }

        var duplicateIdentity = await _employeeRepository.FindDuplicateIdentityAsync(
            firstName,
            lastName,
            phone,
            dateOfJoining,
            excludeEmployeeId,
            cancellationToken);

        if (duplicateIdentity is not null)
        {
            throw new ConflictException(
                $"A matching employee already exists (Employee Code: {duplicateIdentity.EmployeeCode}).");
        }

        if (userId.HasValue)
        {
            if (!await _employeeRepository.UserExistsAsync(userId.Value, cancellationToken))
            {
                throw new ValidationException("User link validation failed.", new Dictionary<string, string[]>
                {
                    ["UserId"] = [$"User with ID {userId.Value} does not exist."]
                });
            }

            if (await _employeeRepository.ExistsByUserIdAsync(userId.Value, excludeEmployeeId, cancellationToken))
            {
                throw new ConflictException($"User ID {userId.Value} is already linked to another employee.");
            }
        }
    }

    private static EmployeeResponseDto MapToResponse(Employee employee) => new()
    {
        Id = employee.Id,
        EmployeeCode = employee.EmployeeCode,
        FirstName = employee.FirstName,
        LastName = employee.LastName,
        Email = employee.Email,
        Phone = employee.Phone,
        Designation = employee.Designation,
        DepartmentId = employee.DepartmentId,
        DepartmentName = employee.Department?.Name ?? string.Empty,
        Shift = employee.Shift.ToString(),
        MonthlyGrossSalary = employee.MonthlyGrossSalary,
        DateOfJoining = employee.DateOfJoining,
        EmploymentStatus = employee.EmploymentStatus.ToString(),
        UserId = employee.UserId,
        CreatedAt = employee.CreatedAt,
        UpdatedAt = employee.UpdatedAt
    };
}
