using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.SoupKitchen.Application.DonationCommands;
using TSQR.SoupKitchen.Domain.Aggregates.DonationAggregate;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;
using TSQR.SoupKitchen.WebApi.Queries;

namespace TSQR.SoupKitchen.WebApi.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/donations")]
public sealed class DonationsReadController(
    IInteractor<GetDonationsQuery, PagedResult<DonationListItem>> getDonations
) : ControllerBase
{
    [HttpGet]
    public async Task<PagedResult<DonationListItem>> GetDonations(
        [FromQuery] int? eventId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await getDonations.ExecuteAsync(new GetDonationsQuery(eventId, page, pageSize));
    }
}

[ApiController]
[Route("api/donations")]
[Authorize]
public sealed class DonationsCommandController(
    IInteractor<CreateDonationCommand, Result<DonationId>> createDonation
) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateDonationRequest request)
    {
        var result = await createDonation.ExecuteAsync(
            new CreateDonationCommand(request.EventId, request.DonorName, request.Item, request.Quantity, request.Notes, (request.CommunityId <= 0 ? 1 : request.CommunityId)));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("CreateFailed", result.Error?.Message ?? "Failed to record donation"));
        return Ok(new { id = ((DonationId)result.Value!).Value });
    }
}
