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
    IRepository<Event, EventId> events,
    IDomainEventDispatcher dispatcher) : IInteractor<CreateMealCommand, Result<MealId>>
{
    public async Task<Result<MealId>> ExecuteAsync(CreateMealCommand request, CancellationToken ct = default)
    {
        var @event = await events.GetByIdAsync(new EventId(request.EventId), ct);
        if (@event is null || @event.CommunityId != request.CommunityId)
            return new NotFoundError("EventNotFound", "Event not found.");

        var addResult = @event.AddMeal(
            request.Name,
            request.Description,
            (MealCategory)request.Category,
            request.QuantityNeeded,
            request.QuantityPrepared,
            request.CommunityId);
        if (addResult.IsFailure)
            return addResult.Error;

        var meal = addResult.Value;
        events.Update(@event);
        await events.UnitOfWork.SaveChangesAsync(ct);
        await DomainEventDispatch.DispatchPostCommitAsync(@event, dispatcher, ct);
        return meal.Id;
    }
}
