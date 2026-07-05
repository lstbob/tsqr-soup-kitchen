using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.SoupKitchen.Application.GuestCommands;
using TSQR.SoupKitchen.Domain.Aggregates.GuestAggregate;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;
using TSQR.SoupKitchen.WebApi.Queries;

namespace TSQR.SoupKitchen.WebApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/guests")]
public sealed class GuestsReadController(
    IInteractor<GetGuestsQuery, PagedResult<GuestListItem>> getGuests
) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<GuestListItem>> GetGuests(
        [FromQuery] int? eventId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await getGuests.ExecuteAsync(new GetGuestsQuery(eventId, page, pageSize));
    }
}

[ApiController]
[Route("api/guests")]
[Authorize]
public sealed class GuestsCommandController(
    IInteractor<CreateGuestCommand, Result<GuestId>> createGuest
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGuestRequest request)
    {
        var result = await createGuest.ExecuteAsync(
            new CreateGuestCommand(request.EventId, request.Name, request.ContactInfo, request.GuestCount, (request.CommunityId <= 0 ? 1 : request.CommunityId)));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("CreateFailed", result.Error?.Message ?? "Failed to register guest"));
        return Ok(new { id = ((GuestId)result.Value!).Value });
    }
}
