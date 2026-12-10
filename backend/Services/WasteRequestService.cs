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
                    return WasteRequestOperationResult.Invalid("X-User-Id", $"Пользователя с id={createdByUserId} нет");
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
        var item = await _db.WasteRequests.FirstOrDefaultAsync(r => r.Id == id);
        if (item is null)
        {
            return WasteRequestOperationResult.NotFound();
        }

        if (!await _db.Users.AnyAsync(u => u.Id == assigneeUserId))
        {
            return WasteRequestOperationResult.Invalid("assigneeUserId", $"Пользователя с id={assigneeUserId} нет");
        }

        if (item.Status != WasteRequestStatus.New)
        {
            return WasteRequestOperationResult.Conflict(
                $"Назначить исполнителя можно только новой заявке. Текущий статус: {item.Status}");
        }

        item.AssigneeUserId = assigneeUserId;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync();
        return WasteRequestOperationResult.Success(item);
    }

    public async Task<WasteRequestOperationResult> ChangeStatusAsync(int id, WasteRequestStatus newStatus, int callerUserId)
    {
        var item = await _db.WasteRequests.FirstOrDefaultAsync(r => r.Id == id);
        if (item is null)
        {
            return WasteRequestOperationResult.NotFound();
        }

        var error = CheckTransition(item, newStatus, callerUserId);
        if (error is not null)
        {
            return WasteRequestOperationResult.Conflict(error);
        }

        item.Status = newStatus;
        item.UpdatedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync();
        return WasteRequestOperationResult.Success(item);
    }

    // переходы как в docs/data-model.md; роль заведующего для отмены проверим в ЛР11
    private static string? CheckTransition(WasteRequest current, WasteRequestStatus newStatus, int callerUserId)
    {
        var from = current.Status;

        if (from == WasteRequestStatus.New && newStatus == WasteRequestStatus.InProgress
            || from == WasteRequestStatus.InProgress && newStatus == WasteRequestStatus.Closed)
        {
            if (current.AssigneeUserId is null)
            {
                return "Нельзя взять заявку в работу: исполнитель не назначен";
            }

            if (current.AssigneeUserId != callerUserId)
            {
                return "Менять статус может только назначенный исполнитель заявки";
            }

            return null;
        }

        if (from == WasteRequestStatus.New && newStatus == WasteRequestStatus.Cancelled)
        {
            return null;
        }

        return $"Недопустимый переход статуса: {from} → {newStatus}";
    }
}
