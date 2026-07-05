namespace TSQR.SoupKitchen.WebApi.Controllers.Dtos;

public record CreateEventRequest(string Name, string Description, DateTime EventDate, string Location, int? MaxGuests, int CommunityId);

public record UpdateEventRequest(int Id, string Name, string Description, DateTime EventDate, string Location, int Status, int? MaxGuests, int CommunityId);

public record CreateMealRequest(int EventId, string Name, string Description, int Category, int QuantityNeeded, int QuantityPrepared, int CommunityId);

public record CreateVolunteerRequest(int EventId, int MemberId, int Role, decimal? HoursScheduled, string? Notes, int CommunityId);

public record CreateDonationRequest(int EventId, string DonorName, string Item, int Quantity, string? Notes, int CommunityId);

public record CreateGuestRequest(int EventId, string Name, string? ContactInfo, int GuestCount, int CommunityId);
