using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
public sealed class VolunteersCommandController(
    IInteractor<CreateVolunteerCommand, Result<VolunteerId>> createVolunteer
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
}
