global using TSQR.Common.DomainKernel;
global using TSQR.Common.Errors;
global using TSQR.Common.Interactors;
global using TSQR.Common.Results;
global using TSQR.SoupKitchen.Domain;
global using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;
// EventId clashes with Microsoft.Extensions.Logging.EventId; alias resolves it.
global using EventId = TSQR.SoupKitchen.Domain.Aggregates.EventAggregate.EventId;
global using Event = TSQR.SoupKitchen.Domain.Aggregates.EventAggregate.Event;
global using TSQR.SoupKitchen.Domain.Aggregates.DonationAggregate;
global using TSQR.SoupKitchen.Domain.Aggregates.VolunteerShiftAggregate;
