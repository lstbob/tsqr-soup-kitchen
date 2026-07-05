using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.SoupKitchen.Application.EventCommands;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;
using TSQR.SoupKitchen.WebApi.Queries;

namespace TSQR.SoupKitchen.WebApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/events")]
public sealed class EventsController(
    IInteractor<GetEventsQuery, PagedResult<EventListItem>> getEvents,
    IInteractor<GetEventByIdQuery, EventDetail?> getEventById
) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<EventListItem>> GetEvents(
        [FromQuery] int? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await getEvents.ExecuteAsync(new GetEventsQuery(status, page, pageSize));
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<EventDetail>> GetEvent(int id)
    {
        var result = await getEventById.ExecuteAsync(new GetEventByIdQuery(id));
        if (result is null) return NotFound();
        return result;
    }
}

[ApiController]
[Route("api/events")]
[Authorize]
public sealed class EventsCommandController(
    IInteractor<CreateEventCommand, Result<EventId>> createEvent,
    IInteractor<UpdateEventCommand, Result> updateEvent
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateEventRequest request)
    {
        var result = await createEvent.ExecuteAsync(
            new CreateEventCommand(request.Name, request.Description, request.EventDate, request.Location, request.MaxGuests, (request.CommunityId <= 0 ? 1 : request.CommunityId)));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("CreateFailed", result.Error?.Message ?? "Failed to create event"));
        return Ok(new { id = ((EventId)result.Value!).Value });
    }

    [HttpPost("update")]
    public async Task<IActionResult> Update([FromBody] UpdateEventRequest request)
    {
        var result = await updateEvent.ExecuteAsync(
            new UpdateEventCommand(request.Id, request.Name, request.Description, request.EventDate, request.Location, request.Status, request.MaxGuests, (request.CommunityId <= 0 ? 1 : request.CommunityId)));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("UpdateFailed", result.Error?.Message ?? "Failed to update event"));
        return Ok();
    }
}
