namespace TSQR.SoupKitchen.WebApi.Controllers.Dtos;

public record CreateEventRequest(
    string Name,
    string Description,
    DateTime EventDate,
    string Location,
    int? MaxGuests);

public record UpdateEventRequest(
    int Id,
    string Name,
    string Description,
    DateTime EventDate,
    string Location,
    int Status,
    int? MaxGuests);

public record CreateMealRequest(
    int EventId,
    string Name,
    string Description,
    int Category,
    int QuantityNeeded,
    int QuantityPrepared);

public record CreateVolunteerRequest(
    int EventId,
    int MemberId,
    int Role,
    decimal? HoursScheduled,
    string? Notes);

public record CreateDonationRequest(
    int EventId,
    string DonorName,
    string Item,
    int Quantity,
    string? Notes);

public record CreateGuestRequest(
    int EventId,
    string Name,
    string? ContactInfo,
    int GuestCount);

public record GuestTransitionRequest(int EventId);

public record VolunteerTransitionRequest(int EventId);

public record CorrectDonationQuantityRequest(int EventId, int Quantity);
