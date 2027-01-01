using CareBridge.HrmsService.Domain.Entities;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface IEmployeeRepository
{
    Task<Employee?> GetByIdWithDepartmentAsync(int id, CancellationToken cancellationToken = default);
    Task<(List<Employee> Items, int TotalCount)> GetPagedAsync(
        int page,
        int pageSize,
        string? search,
        int? departmentId,
        EmploymentStatus? status,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmployeeCodeAsync(string employeeCode, int? excludeEmployeeId = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsByEmailAsync(string email, int? excludeEmployeeId = null, CancellationToken cancellationToken = default);
    Task<Employee?> FindDuplicateIdentityAsync(
        string firstName,
        string lastName,
        string phone,
        DateOnly dateOfJoining,
        int? excludeEmployeeId = null,
        CancellationToken cancellationToken = default);
    Task<bool> ExistsByUserIdAsync(int userId, int? excludeEmployeeId = null, CancellationToken cancellationToken = default);
    Task<bool> DepartmentExistsAndActiveAsync(int departmentId, CancellationToken cancellationToken = default);
    Task<bool> UserExistsAsync(int userId, CancellationToken cancellationToken = default);
    Task<List<Department>> GetActiveDepartmentsAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Employee employee, CancellationToken cancellationToken = default);
    Task UpdateAsync(Employee employee, CancellationToken cancellationToken = default);
}
