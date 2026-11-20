using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
public sealed class GuestsCommandController(
    IInteractor<CreateGuestCommand, Result<GuestId>> createGuest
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
}
