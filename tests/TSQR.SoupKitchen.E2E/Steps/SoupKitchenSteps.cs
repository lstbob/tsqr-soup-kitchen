using System.Globalization;
using System.Text.Json;
using Reqnroll;
using TSQR.SoupKitchen.E2E.Support;

namespace TSQR.SoupKitchen.E2E.Steps;

[Binding]
public sealed class SoupKitchenSteps(ScenarioState state, SoupKitchenState kitchen, ApiSteps api)
{
    private const string Events = "/api/soup-kitchen/events";
    private const string Guests = "/api/soup-kitchen/guests";
    private const string Volunteers = "/api/soup-kitchen/volunteers";
    private const string Donations = "/api/soup-kitchen/donations";

    [Given("an event named {string} exists")]
    public async Task GivenAnEventExists(string name)
    {
        await PostEvent(name, DateTime.UtcNow.AddDays(2), null);
        AssertCreated("event");
    }

    [Given("an event named {string} with room for {int} guests exists")]
    public async Task GivenAnEventWithRoomExists(string name, int maxGuests)
    {
        await PostEvent(name, DateTime.UtcNow.AddDays(2), maxGuests);
        AssertCreated("event");
    }

    [When("I create an event named {string} for {int} days from now with room for {int} guests")]
    public Task WhenICreateAnEventInTheFuture(string name, int days, int maxGuests) =>
        PostEvent(name, DateTime.UtcNow.AddDays(days), maxGuests);

    [When("I create an event named {string} dated {int} days ago")]
    public Task WhenICreateAnEventInThePast(string name, int days) =>
        PostEvent(name, DateTime.UtcNow.AddDays(-days), null);

    [When("I open the created event")]
    public Task WhenIOpenTheCreatedEvent() => api.WhenIGet($"{Events}/{RequiredEventId()}");

    [When("I register the guest {string} for {int} people at the event")]
    public Task WhenIRegisterAGuest(string name, int guestCount) =>
        api.WhenIPost(
            Guests,
            JsonSerializer.Serialize(new
            {
                eventId = RequiredEventIdNumber(),
                name,
                contactInfo = "guest@example.org",
                guestCount,
            }));

    [When("I register member {int} as a volunteer cook at the event")]
    public Task WhenIRegisterAVolunteer(int memberId) =>
        api.WhenIPost(
            Volunteers,
            JsonSerializer.Serialize(new
            {
                eventId = RequiredEventIdNumber(),
                memberId,
                role = 1,
            }));

    [When("I record a donation of {int} {string} from {string} at the event")]
    public Task WhenIRecordADonation(int quantity, string item, string donorName) =>
        api.WhenIPost(
            Donations,
            JsonSerializer.Serialize(new
            {
                eventId = RequiredEventIdNumber(),
                donorName,
                item,
                quantity,
                notes = "Recorded by the e2e tests",
            }));

    [When("I list the guests of the event")]
    public Task WhenIListTheGuests() => api.WhenIGet($"{Guests}?eventId={RequiredEventId()}&pageSize=100");

    [When("I list the donations of the event")]
    public Task WhenIListTheDonations() => api.WhenIGet($"{Donations}?eventId={RequiredEventId()}&pageSize=100");

    [Then("the event list contains the event")]
    public void ThenTheEventListContainsTheEvent()
    {
        var id = RequiredEventId();
        using var json = JsonDocument.Parse(state.Body ?? string.Empty);
        Assert.True(json.RootElement.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array,
            "The response JSON has no list at \"items\".");

        var found = items.EnumerateArray().Any(item =>
            item.TryGetProperty("id", out var itemId) && IdText(itemId) == id);
        Assert.True(found, $"The event list does not contain the event with id {id}.");
    }

    private async Task PostEvent(string name, DateTime eventDate, int? maxGuests)
    {
        var body = JsonSerializer.Serialize(new
        {
            name,
            description = "Meal event created by the e2e tests",
            eventDate = eventDate.ToString("o", CultureInfo.InvariantCulture),
            location = "Community hall",
            maxGuests,
        });
        await api.WhenIPost(Events, body);

        kitchen.EventId = null;
        if ((int)state.Response!.StatusCode == 200)
        {
            using var json = JsonDocument.Parse(state.Body!);
            kitchen.EventId = IdText(json.RootElement.GetProperty("id"));
        }
    }

    private void AssertCreated(string what) =>
        Assert.True(kitchen.EventId is not null,
            $"The {what} was not created. Status {(int)state.Response!.StatusCode}: {state.Body}");

    private string RequiredEventId() =>
        kitchen.EventId ?? throw new InvalidOperationException("No event was created in this scenario.");

    private int RequiredEventIdNumber() => int.Parse(RequiredEventId(), CultureInfo.InvariantCulture);

    private static string IdText(JsonElement element) =>
        element.ValueKind == JsonValueKind.String ? element.GetString()! : element.GetRawText();
}
