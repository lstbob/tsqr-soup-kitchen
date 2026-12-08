using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TSQR.Common.Authorization;
using TSQR.SoupKitchen.Application.MealCommands;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;
using TSQR.SoupKitchen.WebApi.Queries;

namespace TSQR.SoupKitchen.WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/meals")]
public sealed class MealsReadController(
    IInteractor<GetMealsQuery, PagedResult<MealListItem>> getMeals
) : CommunityControllerBase
{
    [HttpGet]
    public async Task<PagedResult<MealListItem>> GetMeals(
        [FromQuery] int? eventId,
        [FromQuery] int? category,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        return await getMeals.ExecuteAsync(
            new GetMealsQuery(CommunityId, eventId, category, page, pageSize));
    }
}

[ApiController]
[Route("api/meals")]
[Authorize]
[Authorize(Policy = Permissions.SoupKitchenManage)]
public sealed class MealsCommandController(
    IInteractor<CreateMealCommand, Result<MealId>> createMeal
) : CommunityControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateMealRequest request)
    {
        var result = await createMeal.ExecuteAsync(
            new CreateMealCommand(
                request.EventId,
                request.Name,
                request.Description,
                request.Category,
                request.QuantityNeeded,
                request.QuantityPrepared,
                CommunityId));
        if (!result.IsSuccess)
            return BadRequest(new ErrorResponse("CreateFailed", result.Error?.Message ?? "Failed to create meal"));
        return Ok(new { id = ((MealId)result.Value!).Value });
    }
}
