using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Common.Authorization;
using TSQR.Common.Errors;
using TSQR.SoupKitchen.Application.GuestCommands;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;
using TSQR.SoupKitchen.WebApi.Queries;

namespace TSQR.SoupKitchen.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/guests")]
public sealed class GuestsReadController(
    IInteractor<GetGuestsQuery, PagedResult<GuestListItem>> getGuests
) : CommunityControllerBase
{
    [HttpGet]
    [Authorize(Policy = Permissions.SoupKitchenManage)]
    public async Task<PagedResult<GuestListItem>> GetGuests(
        [FromQuery] int? eventId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await getGuests.ExecuteAsync(
            new GetGuestsQuery(CommunityId, eventId, page, pageSize));
    }
}

[ApiController]
[Route("api/guests")]
[Authorize]
[Authorize(Policy = Permissions.SoupKitchenManage)]
public sealed class GuestsCommandController(
    IInteractor<CreateGuestCommand, Result<GuestId>> createGuest,
    IInteractor<TransitionGuestCommand, Result> transitionGuest
) : CommunityControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGuestRequest request)
    {
        var result = await createGuest.ExecuteAsync(
            new CreateGuestCommand(
                request.EventId,
                request.Name,
                request.ContactInfo,
                request.GuestCount,
                CommunityId));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("CreateFailed", result.Error?.Message ?? "Failed to register guest"));
        return Ok(new { id = ((GuestId)result.Value!).Value });
    }

    [HttpPost("{id:int}/confirm")]
    public Task<IActionResult> Confirm(int id, [FromBody] GuestTransitionRequest request) =>
        Transition(id, request, GuestTransition.Confirm);

    [HttpPost("{id:int}/cancel")]
    public Task<IActionResult> Cancel(int id, [FromBody] GuestTransitionRequest request) =>
        Transition(id, request, GuestTransition.Cancel);

    private async Task<IActionResult> Transition(
        int id,
        GuestTransitionRequest request,
        GuestTransition transition)
    {
        var result = await transitionGuest.ExecuteAsync(
            new TransitionGuestCommand(request.EventId, id, transition, CommunityId));
        if (!result.IsSuccess)
        {
            if (result.Error is NotFoundError)
                return NotFound(new ErrorResponse(result.Error.Code, result.Error.Message));

            return BadRequest(new ErrorResponse(
                "TransitionFailed",
                result.Error?.Message ?? "Failed to transition guest"));
        }

        return Ok();
    }
}
