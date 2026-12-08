using System.Net.Http.Json;
using TSQR.SoupKitchen.IntegrationTests.Support;
using TSQR.SoupKitchen.WebApi.Controllers.Dtos;

namespace TSQR.SoupKitchen.IntegrationTests;

public sealed class MealsIntegrationTests(SoupKitchenApiFixture fixture) : IntegrationTestBase(fixture)
{
    [Fact]
    public async Task Create_ReturnsIdAndListsMeal()
    {
        using var client = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Meal event");

        var response = await client.PostAsJsonAsync(
            "/api/meals",
            new CreateMealRequest(eventId, "Pumpkin soup", "Creamy", 1, 30, 10));
        var mealId = await ReadIdAsync(response);

        var page = await GetAsync<PagedResult<MealListItem>>(client, $"/api/meals?eventId={eventId}&page=1&pageSize=20");
        var meal = Assert.Single(page.Items);
        Assert.Equal(mealId, meal.Id);
        Assert.Equal(eventId, meal.EventId);
        Assert.Equal("Meal event", meal.EventName);
        Assert.Equal("Pumpkin soup", meal.Name);
        Assert.Equal(1, meal.Category);
        Assert.Equal("Soup", meal.CategoryName);
        Assert.Equal(30, meal.QuantityNeeded);
        Assert.Equal(10, meal.QuantityPrepared);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task List_Pages()
    {
        var communityId = SoupKitchenApiFixture.NextCommunityId();
        using var client = Fixture.CreateManagerClient(communityId);
        using var other = Fixture.CreateManagerClient(SoupKitchenApiFixture.NextCommunityId());
        var eventId = await CreateEventAsync(client, "Paged meals");
        var otherEventId = await CreateEventAsync(other, "Other meals");
        foreach (var name in new[] { "Bread", "Salad", "Stew" })
        {
            await ReadIdAsync(await client.PostAsJsonAsync(
                "/api/meals", new CreateMealRequest(eventId, name, "Fresh", 2, 10, 0)));
        }
        await ReadIdAsync(await other.PostAsJsonAsync(
            "/api/meals", new CreateMealRequest(otherEventId, "Foreign", "Fresh", 2, 10, 0)));

        var first = await GetAsync<PagedResult<MealListItem>>(client, "/api/meals?page=1&pageSize=2");
        var second = await GetAsync<PagedResult<MealListItem>>(client, "/api/meals?page=2&pageSize=2");

        Assert.Equal(["Bread", "Salad"], first.Items.Select(x => x.Name));
        Assert.Equal(["Stew"], second.Items.Select(x => x.Name));
        Assert.Equal(3, first.TotalCount);
        Assert.Equal(3, second.TotalCount);
        Assert.Equal("Main Dish", first.Items[0].CategoryName);
    }
}
