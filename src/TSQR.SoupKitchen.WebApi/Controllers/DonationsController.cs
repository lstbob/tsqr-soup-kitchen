using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Common.Authorization;
using TSQR.Common.Errors;
using TSQR.SoupKitchen.Application.DonationCommands;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;
using TSQR.SoupKitchen.WebApi.Queries;

namespace TSQR.SoupKitchen.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/donations")]
public sealed class DonationsReadController(
    IInteractor<GetDonationsQuery, PagedResult<DonationListItem>> getDonations
) : CommunityControllerBase
{
    [HttpGet]
    public async Task<PagedResult<DonationListItem>> GetDonations(
        [FromQuery] int? eventId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await getDonations.ExecuteAsync(
            new GetDonationsQuery(CommunityId, eventId, page, pageSize));
    }
}

[ApiController]
[Route("api/donations")]
[Authorize]
[Authorize(Policy = Permissions.SoupKitchenManage)]
public sealed class DonationsCommandController(
    IInteractor<CreateDonationCommand, Result<DonationId>> createDonation,
    IInteractor<CorrectDonationQuantityCommand, Result> correctDonationQuantity
) : CommunityControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateDonationRequest request)
    {
        var result = await createDonation.ExecuteAsync(
            new CreateDonationCommand(
                request.EventId,
                request.DonorName,
                request.Item,
                request.Quantity,
                request.Notes,
                CommunityId));
        if (!result.IsSuccess)
        {
            if (result.Error is NotFoundError)
                return NotFound(new ErrorResponse(result.Error.Code, result.Error.Message));

            return BadRequest(new ErrorResponse("CreateFailed", result.Error?.Message ?? "Failed to record donation"));
        }

        return Ok(new { id = ((DonationId)result.Value!).Value });
    }

    [HttpPost("{id:int}/quantity")]
    public async Task<IActionResult> CorrectQuantity(
        int id,
        [FromBody] CorrectDonationQuantityRequest request)
    {
        var result = await correctDonationQuantity.ExecuteAsync(
            new CorrectDonationQuantityCommand(request.EventId, id, request.Quantity, CommunityId));
        if (!result.IsSuccess)
        {
            if (result.Error is NotFoundError)
                return NotFound(new ErrorResponse(result.Error.Code, result.Error.Message));

            return BadRequest(new ErrorResponse(
                "CorrectQuantityFailed",
                result.Error?.Message ?? "Failed to correct donation quantity"));
        }

        return Ok();
    }
}
