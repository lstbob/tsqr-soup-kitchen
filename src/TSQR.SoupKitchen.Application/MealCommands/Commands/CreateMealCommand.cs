namespace TSQR.SoupKitchen.Application.MealCommands;

public record CreateMealCommand(
    int EventId,
    string Name,
    string Description,
    int Category,
    int QuantityNeeded,
    int QuantityPrepared,
    int CommunityId);

public sealed class CreateMealCommandHandler(
    IRepository<Meal, MealId> mealRepository) : IInteractor<CreateMealCommand, Result<MealId>>
{
    public async Task<Result<MealId>> ExecuteAsync(CreateMealCommand request, CancellationToken ct = default)
    {
        var meal = new Meal(
            request.EventId,
            request.Name,
            request.Description,
            (MealCategory)request.Category,
            request.QuantityNeeded,
            request.QuantityPrepared,
            request.CommunityId);
        await mealRepository.AddAsync(meal, ct);
        await mealRepository.UnitOfWork.SaveChangesAsync(ct);
        return meal.Id;
    }
}
