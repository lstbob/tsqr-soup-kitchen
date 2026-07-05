namespace TSQR.SoupKitchen.WebApi.Controllers.Dtos;

public record EventListItem(
    int Id,
    string Name,
    string Description,
    DateTime? EventDate,
    string Location,
    int Status,
    string StatusName,
    int? MaxGuests,
    int TotalGuests,
    int TotalMeals,
    int TotalVolunteers);

public record EventDetail(
    int Id,
    string Name,
    string Description,
    DateTime? EventDate,
    string Location,
    int Status,
    string StatusName,
    int? MaxGuests,
    int TotalGuests,
    int TotalMeals,
    int TotalVolunteers);

public record MealListItem(
    int Id,
    int EventId,
    string EventName,
    string Name,
    string Description,
    int Category,
    string CategoryName,
    int QuantityNeeded,
    int QuantityPrepared);

public record VolunteerListItem(
    int Id,
    int EventId,
    string EventName,
    int MemberId,
    string MemberName,
    int Role,
    string RoleName,
    int Status,
    string StatusName,
    decimal? HoursScheduled);

public record DonationListItem(
    int Id,
    int EventId,
    string EventName,
    string DonorName,
    string Item,
    int Quantity,
    DateTime DonationDate,
    string? Notes);

public record GuestListItem(
    int Id,
    int EventId,
    string EventName,
    string Name,
    string? ContactInfo,
    int GuestCount,
    int Status,
    string StatusName);

public record DashboardStats(int TotalEvents, int UpcomingEvents, int TotalVolunteers, int TotalDonations, int TotalGuests);

public record PagedResult<T>(List<T> Items, int TotalCount, int Page, int PageSize);
