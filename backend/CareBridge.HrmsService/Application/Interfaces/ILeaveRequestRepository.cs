using CareBridge.HrmsService.Domain.Entities;
using CareBridge.HrmsService.Domain.Enums;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface ILeaveRequestRepository
{
    Task<List<LeaveRequest>> GetAllWithDetailsAsync(CancellationToken cancellationToken = default);
    Task<LeaveRequest?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasOverlappingRequestAsync(
        int employeeId,
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default);
    Task<List<Holiday>> GetHolidaysInRangeAsync(
        DateOnly fromDate,
        DateOnly toDate,
        CancellationToken cancellationToken = default);
    Task AddAsync(LeaveRequest leaveRequest, CancellationToken cancellationToken = default);
    Task<(bool Transitioned, int MarkedCount, int PreservedCount, List<DateOnly> PreservedDates)> ApproveWithAttendanceTransactionAsync(
        int leaveRequestId,
        int reviewerUserId,
        string? reviewerNotes,
        IReadOnlyCollection<DateOnly> eligibleWorkingDates,
        CancellationToken cancellationToken = default);
    Task<bool> TryRejectAsync(
        int leaveRequestId,
        int reviewerUserId,
        string reviewerNotes,
        CancellationToken cancellationToken = default);
}
