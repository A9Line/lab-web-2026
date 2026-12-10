using System.Security.Claims;
using backend.Auth;
using backend.Dtos;
using backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace backend.Controllers;

[ApiController]
[Authorize]
[Route("api/waste-requests")]
public class WasteRequestsController : ControllerBase
{
    private readonly IWasteRequestService _service;
    private int CurrentUserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public WasteRequestsController(IWasteRequestService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<WasteRequestResponse>>> GetWasteRequests()
    {
        var items = await _service.GetAllAsync();
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<WasteRequestResponse>> GetWasteRequest(int id)
    {
        var item = await _service.GetByIdAsync(id);
        if (item is null)
        {
            return NotFoundProblem(id);
        }

        return Ok(item);
    }

    [HttpGet("assignees")]
    [Authorize(Roles = UserRoles.LabHead + "," + UserRoles.EcoResponsible)]
    public async Task<ActionResult<IEnumerable<AssigneeResponse>>> GetAssignees()
    {
        return Ok(await _service.GetAssigneesAsync());
    }

    [HttpPost]
    [Authorize(Roles = UserRoles.LabHead)]
    public async Task<ActionResult<WasteRequestResponse>> CreateWasteRequest(CreateWasteRequestRequest request)
    {
        var result = await _service.CreateAsync(request, CurrentUserId);
        if (result.Outcome != WasteRequestOutcome.Success)
        {
            return ToActionResult(0, result);
        }

        var created = result.Item!;
        return CreatedAtAction(nameof(GetWasteRequest), new { id = created.Id }, WasteRequestResponse.From(created));
    }

    [HttpPatch("{id:int}/assignee")]
    [Authorize(Roles = UserRoles.LabHead + "," + UserRoles.EcoResponsible)]
    public async Task<ActionResult<WasteRequestResponse>> AssignWasteRequest(
        int id,
        AssignWasteRequestRequest request)
    {
        return ToActionResult(id, await _service.AssignExecutorAsync(id, request.AssigneeUserId!.Value));
    }

    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<WasteRequestResponse>> ChangeWasteRequestStatus(
        int id,
        ChangeWasteRequestStatusRequest request)
    {
        var role = User.FindFirstValue(ClaimTypes.Role);
        return ToActionResult(id, await _service.ChangeStatusAsync(id, request.Status!.Value, CurrentUserId, role));
    }

    private ActionResult<WasteRequestResponse> ToActionResult(int id, WasteRequestOperationResult result)
    {
        switch (result.Outcome)
        {
            case WasteRequestOutcome.Success:
                return Ok(WasteRequestResponse.From(result.Item!));
            case WasteRequestOutcome.NotFound:
                return NotFoundProblem(id);
            case WasteRequestOutcome.Forbidden:
                return Forbid();
            case WasteRequestOutcome.Invalid:
                ModelState.AddModelError(result.Field!, result.Error!);
                return ValidationProblem(ModelState);
            default:
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Действие противоречит состоянию заявки",
                    detail: result.Error);
        }
    }

    private ObjectResult NotFoundProblem(int id)
    {
        return Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "Заявка не найдена",
            detail: $"Заявки с id={id} нет");
    }
}
