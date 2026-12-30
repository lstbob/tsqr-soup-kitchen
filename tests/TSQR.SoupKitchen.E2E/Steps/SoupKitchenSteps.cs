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
    public Task WhenIRegisterAVolunteer(int memberId) => RegisterVolunteer(RequiredEventIdNumber(), memberId);

    [Given("member {int} is signed up as a volunteer cook at the event")]
    public async Task GivenMemberIsSignedUpAsAVolunteer(int memberId)
    {
        await RegisterVolunteer(RequiredEventIdNumber(), memberId);
        Assert.True(kitchen.VolunteerId is not null,
            $"The volunteer was not signed up. Status {(int)state.Response!.StatusCode}: {state.Body}");
    }

    [When("I register member {int} as a volunteer cook at an event that does not exist")]
    public Task WhenIRegisterAVolunteerAtAMissingEvent(int memberId) => RegisterVolunteer(MissingId, memberId);

    [Given("I confirm the volunteer sign-up")]
    [When("I confirm the volunteer sign-up")]
    public Task WhenIConfirmTheVolunteerSignUp() =>
        TransitionVolunteer(RequiredVolunteerId(), "confirm", RequiredEventIdNumber());

    [Given("I cancel the volunteer sign-up")]
    [When("I cancel the volunteer sign-up")]
    public Task WhenICancelTheVolunteerSignUp() =>
        TransitionVolunteer(RequiredVolunteerId(), "cancel", RequiredEventIdNumber());

    [When("I confirm a volunteer sign-up that does not exist at the event")]
    public Task WhenIConfirmAMissingVolunteerSignUp() =>
        TransitionVolunteer(MissingId.ToString(CultureInfo.InvariantCulture), "confirm", RequiredEventIdNumber());

    [When("I cancel the volunteer sign-up at an event that does not exist")]
    public Task WhenICancelTheVolunteerSignUpAtAMissingEvent() =>
        TransitionVolunteer(RequiredVolunteerId(), "cancel", MissingId);

    [When("I list the volunteers of the event")]
    public Task WhenIListTheVolunteers() => api.WhenIGet($"{Volunteers}?eventId={RequiredEventId()}&pageSize=100");

    private const int MissingId = 999_999_999;

    [When("I record a donation of {int} {string} from {string} at the event")]
    public Task WhenIRecordADonation(int quantity, string item, string donorName) =>
        RecordDonation(RequiredEventIdNumber(), quantity, item, donorName);

    [Given("I record a donation of {int} {string} from {string} at the event")]
    public async Task GivenIRecordADonation(int quantity, string item, string donorName)
    {
        await RecordDonation(RequiredEventIdNumber(), quantity, item, donorName);
        Assert.True(kitchen.DonationId is not null,
            $"The donation was not recorded. Status {(int)state.Response!.StatusCode}: {state.Body}");
    }

    [When("I record a donation of {int} {string} from {string} at an event that does not exist")]
    public Task WhenIRecordADonationAtAMissingEvent(int quantity, string item, string donorName) =>
        RecordDonation(MissingId, quantity, item, donorName);

    [When("I correct the quantity of the donation to {int}")]
    public Task WhenICorrectTheQuantity(int quantity) =>
        CorrectQuantity(
            kitchen.DonationId ?? throw new InvalidOperationException("No donation was recorded in this scenario."),
            quantity);

    [When("I correct the quantity of a donation that does not exist at the event to {int}")]
    public Task WhenICorrectTheQuantityOfAMissingDonation(int quantity) =>
        CorrectQuantity(MissingId.ToString(CultureInfo.InvariantCulture), quantity);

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

    private async Task RecordDonation(int eventId, int quantity, string item, string donorName)
    {
        await api.WhenIPost(
            Donations,
            JsonSerializer.Serialize(new
            {
                eventId,
                donorName,
                item,
                quantity,
                notes = "Recorded by the e2e tests",
            }));

        kitchen.DonationId = null;
        if ((int)state.Response!.StatusCode == 200)
        {
            using var json = JsonDocument.Parse(state.Body!);
            kitchen.DonationId = IdText(json.RootElement.GetProperty("id"));
        }
    }

    private async Task RegisterVolunteer(int eventId, int memberId)
    {
        await api.WhenIPost(
            Volunteers,
            JsonSerializer.Serialize(new { eventId, memberId, role = 1 }));

        kitchen.VolunteerId = null;
        if ((int)state.Response!.StatusCode == 200)
        {
            using var json = JsonDocument.Parse(state.Body!);
            kitchen.VolunteerId = IdText(json.RootElement.GetProperty("id"));
        }
    }

    private Task TransitionVolunteer(string volunteerId, string transition, int eventId) =>
        api.WhenIPost($"{Volunteers}/{volunteerId}/{transition}", JsonSerializer.Serialize(new { eventId }));

    private string RequiredVolunteerId() =>
        kitchen.VolunteerId ?? throw new InvalidOperationException("No volunteer was signed up in this scenario.");

    private Task CorrectQuantity(string donationId, int quantity) =>
        api.WhenIPost(
            $"{Donations}/{donationId}/quantity",
            JsonSerializer.Serialize(new { eventId = RequiredEventIdNumber(), quantity }));

    private void AssertCreated(string what) =>
        Assert.True(kitchen.EventId is not null,
            $"The {what} was not created. Status {(int)state.Response!.StatusCode}: {state.Body}");

    private string RequiredEventId() =>
        kitchen.EventId ?? throw new InvalidOperationException("No event was created in this scenario.");

    private int RequiredEventIdNumber() => int.Parse(RequiredEventId(), CultureInfo.InvariantCulture);

    private static string IdText(JsonElement element) =>
        element.ValueKind == JsonValueKind.String ? element.GetString()! : element.GetRawText();
}
