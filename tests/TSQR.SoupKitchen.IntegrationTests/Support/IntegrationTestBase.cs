using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.IntegrationTests.Support;

[Collection(IntegrationCollection.Name)]
public abstract class IntegrationTestBase(SoupKitchenApiFixture fixture)
{
    protected static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    protected SoupKitchenApiFixture Fixture { get; } = fixture;

    protected static DateTime FutureEventDate() => DateTime.UtcNow.Date.AddDays(7);

    protected async Task<int> CreateEventAsync(HttpClient client, string name, int? maxGuests = null)
    {
        var response = await client.PostAsJsonAsync(
            "/api/events",
            new CreateEventRequest(name, "Integration test event", FutureEventDate(), "Town hall", maxGuests));
        return await ReadIdAsync(response);
    }

    protected static async Task<int> ReadIdAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        return document.RootElement.GetProperty("id").GetInt32();
    }

    protected static async Task<T> GetAsync<T>(HttpClient client, string url)
    {
        var response = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var value = await response.Content.ReadFromJsonAsync<T>(Json);
        return Assert.IsType<T>(value);
    }
}
