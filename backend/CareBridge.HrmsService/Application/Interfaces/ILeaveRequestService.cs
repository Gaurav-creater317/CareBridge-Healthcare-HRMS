using CareBridge.HrmsService.Application.DTOs.Leave;

namespace CareBridge.HrmsService.Application.Interfaces;

public interface ILeaveRequestService
{
    Task<LeaveListResponseDto> GetAllAsync(
        string? search = null,
        int? departmentId = null,
        string? leaveType = null,
        string? status = null,
        DateOnly? fromDate = null,
        DateOnly? toDate = null,
        CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> CreateAsync(CreateLeaveRequestDto dto, CancellationToken cancellationToken = default);
    Task<LeaveApprovalResultDto> ApproveAsync(
        int id,
        int reviewerUserId,
        ApproveLeaveRequestDto? dto,
        CancellationToken cancellationToken = default);
    Task<LeaveRequestDto> RejectAsync(
        int id,
        int reviewerUserId,
        RejectLeaveRequestDto dto,
        CancellationToken cancellationToken = default);
}
