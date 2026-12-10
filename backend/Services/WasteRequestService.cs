using backend.Auth;
using backend.Data;
using backend.Dtos;
using backend.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace backend.Services;

// ЛР10: заявки хранятся в PostgreSQL через EF Core
public sealed class WasteRequestService : IWasteRequestService
{
    private readonly AppDbContext _db;
    private readonly bool _simulateCreateFailure;

    public WasteRequestService(AppDbContext db, IConfiguration configuration, IWebHostEnvironment environment)
    {
        _db = db;

        // учебный сбой для проверки лога, только в Development
        _simulateCreateFailure = environment.IsDevelopment()
            && configuration.GetValue<bool>("FailureSimulation:CreateWasteRequest");
    }

    public async Task<IReadOnlyList<WasteRequestResponse>> GetAllAsync()
    {
        var requests = _db.WasteRequests.AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .ThenByDescending(r => r.Id);
        return await ProjectResponses(requests).ToListAsync();
    }

    public Task<WasteRequestResponse?> GetByIdAsync(int id)
    {
        var requests = _db.WasteRequests.AsNoTracking().Where(r => r.Id == id);
        return ProjectResponses(requests).FirstOrDefaultAsync();
    }

    private static IQueryable<WasteRequestResponse> ProjectResponses(IQueryable<WasteRequest> requests)
    {
        return requests.Select(r => new WasteRequestResponse(
            r.Id, r.Number, r.Title, r.Description, r.Status,
            r.LaboratoryId, r.WasteTypeId, r.CreatedByUserId, r.AssigneeUserId,
            r.CreatedAt, r.UpdatedAt));
    }

    public async Task<IReadOnlyList<AssigneeResponse>> GetAssigneesAsync()
    {
        return await _db.Users.AsNoTracking()
            .Where(user => user.Role == UserRoles.Engineer)
            .OrderBy(user => user.FullName)
            .Select(user => new AssigneeResponse(user.Id, user.FullName))
            .ToListAsync();
    }

    public async Task<WasteRequestOperationResult> CreateAsync(CreateWasteRequestRequest request, int createdByUserId)
    {
        if (_simulateCreateFailure)
        {
            throw new InvalidOperationException("Учебный сбой ЛР8");
        }

        var now = DateTimeOffset.UtcNow;
        var prefix = $"WR-{now.Year}-";
        var numberPattern = prefix + "%";
        // PostgreSQL вычисляет порядковый номер года и вставляет заявку за один запрос.
        try
        {
            var inserted = await _db.WasteRequests.FromSql($"""
                INSERT INTO waste_requests
                    (number, title, description, status, laboratory_id, waste_type_id,
                     created_by_user_id, created_at, updated_at)
                SELECT {prefix} || lpad(next_number, greatest(4, length(next_number)), '0'),
                       {request.Title!}, {request.Description!}, 'New',
                       {request.LaboratoryId!.Value}, {request.WasteTypeId!.Value},
                       {createdByUserId}, {now}, {now}
                FROM (
                    SELECT (coalesce(max(substring(number FROM {prefix.Length + 1})::bigint), 0) + 1)::text AS next_number
                    FROM waste_requests
                    WHERE number LIKE {numberPattern}
                ) AS year_numbers
                RETURNING *
                """)
                .AsNoTracking()
                .ToListAsync();
            return WasteRequestOperationResult.Success(inserted.Single());
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            switch (ex.ConstraintName)
            {
                case "waste_requests_laboratory_id_fkey":
                    return WasteRequestOperationResult.Invalid("laboratoryId", $"Лаборатории с id={request.LaboratoryId} нет");
                case "waste_requests_waste_type_id_fkey":
                    return WasteRequestOperationResult.Invalid("wasteTypeId", $"Типа отхода с id={request.WasteTypeId} нет");
                case "waste_requests_created_by_user_id_fkey":
                    return WasteRequestOperationResult.Forbidden();
                default:
                    throw;
            }
        }
        catch (PostgresException ex) when (ex is
        {
            SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "waste_requests_number_key"
        })
        {
            return WasteRequestOperationResult.Conflict("Номер заявки уже занят, повторите запрос");
        }
    }

    public async Task<WasteRequestOperationResult> AssignExecutorAsync(int id, int assigneeUserId)
    {
        var item = await _db.WasteRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (item is null)
        {
            return WasteRequestOperationResult.NotFound();
        }

        if (!await _db.Users.AnyAsync(u => u.Id == assigneeUserId && u.Role == UserRoles.Engineer))
        {
            return WasteRequestOperationResult.Invalid("assigneeUserId", $"Инженер с id={assigneeUserId} не найден");
        }

        if (item.Status != WasteRequestStatus.New)
        {
            return WasteRequestOperationResult.Conflict(
                $"Назначить исполнителя можно только новой заявке. Текущий статус: {item.Status}");
        }

        var now = DateTimeOffset.UtcNow;
        var changed = await UnchangedRequest(item).ExecuteUpdateAsync(setters => setters
            .SetProperty(r => r.AssigneeUserId, (int?)assigneeUserId)
            .SetProperty(r => r.UpdatedAt, now));
        if (changed == 0)
        {
            return WasteRequestOperationResult.Conflict("Заявка уже изменилась, обновите список.");
        }

        item.AssigneeUserId = assigneeUserId;
        item.UpdatedAt = now;
        return WasteRequestOperationResult.Success(item);
    }

    public async Task<WasteRequestOperationResult> ChangeStatusAsync(
        int id, WasteRequestStatus newStatus, int callerUserId, string? role)
    {
        var requiredRole = newStatus == WasteRequestStatus.Cancelled ? UserRoles.LabHead : UserRoles.Engineer;
        if (role != requiredRole)
        {
            return WasteRequestOperationResult.Forbidden();
        }

        var item = await _db.WasteRequests.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (item is null)
        {
            return WasteRequestOperationResult.NotFound();
        }

        if (requiredRole == UserRoles.Engineer && item.AssigneeUserId != callerUserId)
        {
            return WasteRequestOperationResult.Forbidden();
        }

        var allowed = (item.Status, newStatus) is
            (WasteRequestStatus.New, WasteRequestStatus.InProgress or WasteRequestStatus.Cancelled) or
            (WasteRequestStatus.InProgress, WasteRequestStatus.Closed);
        if (!allowed)
        {
            return WasteRequestOperationResult.Conflict($"Недопустимый переход статуса: {item.Status} → {newStatus}");
        }

        var now = DateTimeOffset.UtcNow;
        var changed = await UnchangedRequest(item).ExecuteUpdateAsync(setters => setters
            .SetProperty(r => r.Status, newStatus)
            .SetProperty(r => r.UpdatedAt, now));
        if (changed == 0)
        {
            return WasteRequestOperationResult.Conflict("Заявка уже изменилась, обновите список.");
        }

        item.Status = newStatus;
        item.UpdatedAt = now;
        return WasteRequestOperationResult.Success(item);
    }

    // Условие сохраняет проверку статуса и исполнителя при параллельном PATCH.
    private IQueryable<WasteRequest> UnchangedRequest(WasteRequest item) => _db.WasteRequests.Where(r =>
        r.Id == item.Id && r.Status == item.Status && r.AssigneeUserId == item.AssigneeUserId);
}
