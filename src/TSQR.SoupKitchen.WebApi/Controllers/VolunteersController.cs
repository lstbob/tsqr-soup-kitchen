using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Common.Authorization;
using TSQR.Common.Errors;
using TSQR.SoupKitchen.Application.VolunteerCommands;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;
using TSQR.SoupKitchen.WebApi.Queries;

namespace TSQR.SoupKitchen.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/volunteers")]
public sealed class VolunteersReadController(
    IInteractor<GetVolunteersQuery, PagedResult<VolunteerListItem>> getVolunteers
) : CommunityControllerBase
{
    [HttpGet]
    public async Task<PagedResult<VolunteerListItem>> GetVolunteers(
        [FromQuery] int? eventId,
        [FromQuery] int? role,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await getVolunteers.ExecuteAsync(
            new GetVolunteersQuery(CommunityId, eventId, role, page, pageSize));
    }
}

[ApiController]
[Route("api/volunteers")]
[Authorize]
[Authorize(Policy = Permissions.SoupKitchenManage)]
public sealed class VolunteersCommandController(
    IInteractor<CreateVolunteerCommand, Result<VolunteerId>> createVolunteer,
    IInteractor<TransitionVolunteerCommand, Result> transitionVolunteer
) : CommunityControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateVolunteerRequest request)
    {
        var result = await createVolunteer.ExecuteAsync(
            new CreateVolunteerCommand(
                request.EventId,
                request.MemberId,
                request.Role,
                request.HoursScheduled,
                request.Notes,
                CommunityId));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("CreateFailed", result.Error?.Message ?? "Failed to register volunteer"));
        return Ok(new { id = ((VolunteerId)result.Value!).Value });
    }

    [HttpPost("{id:int}/confirm")]
    public Task<IActionResult> Confirm(int id, [FromBody] VolunteerTransitionRequest request) =>
        Transition(id, request, VolunteerTransition.Confirm);

    [HttpPost("{id:int}/cancel")]
    public Task<IActionResult> Cancel(int id, [FromBody] VolunteerTransitionRequest request) =>
        Transition(id, request, VolunteerTransition.Cancel);

    private async Task<IActionResult> Transition(
        int id,
        VolunteerTransitionRequest request,
        VolunteerTransition transition)
    {
        var result = await transitionVolunteer.ExecuteAsync(
            new TransitionVolunteerCommand(request.EventId, id, transition, CommunityId));
        if (!result.IsSuccess)
        {
            if (result.Error is NotFoundError)
                return NotFound(new ErrorResponse(result.Error.Code, result.Error.Message));

            return BadRequest(new ErrorResponse(
                "TransitionFailed",
                result.Error?.Message ?? "Failed to transition volunteer"));
        }

        return Ok();
    }
}
