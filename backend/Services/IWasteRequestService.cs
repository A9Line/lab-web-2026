using backend.Dtos;
using backend.Models;

namespace backend.Services;

public interface IWasteRequestService
{
    Task<IReadOnlyList<WasteRequestResponse>> GetAllAsync();

    Task<WasteRequestResponse?> GetByIdAsync(int id);

    Task<IReadOnlyList<AssigneeResponse>> GetAssigneesAsync();

    Task<WasteRequestOperationResult> CreateAsync(CreateWasteRequestRequest request, int createdByUserId);

    Task<WasteRequestOperationResult> AssignExecutorAsync(int id, int assigneeUserId);

    Task<WasteRequestOperationResult> ChangeStatusAsync(int id, WasteRequestStatus newStatus, int callerUserId, string? role);
}
