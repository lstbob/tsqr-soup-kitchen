namespace TSQR.SoupKitchen.Application.VolunteerCommands;

public record CreateVolunteerCommand(
    int EventId,
    int MemberId,
    int Role,
    decimal? HoursScheduled,
    string? Notes,
    int CommunityId);

public sealed class CreateVolunteerCommandHandler(
    IRepository<Volunteer, VolunteerId> volunteerRepository) : IInteractor<CreateVolunteerCommand, Result<VolunteerId>>
{
    public async Task<Result<VolunteerId>> ExecuteAsync(CreateVolunteerCommand request, CancellationToken ct = default)
    {
        var createResult = Volunteer.Create(
            request.EventId,
            request.MemberId,
            (VolunteerRole)request.Role,
            request.HoursScheduled,
            request.Notes,
            request.CommunityId);
        if (createResult.IsFailure)
            return createResult.Error;

        var volunteer = createResult.Value;
        await volunteerRepository.AddAsync(volunteer, ct);
        await volunteerRepository.UnitOfWork.SaveChangesAsync(ct);
        return volunteer.Id;
    }
}
