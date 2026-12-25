using TSQR.Common.DomainKernel;
using TSQR.Common.Errors;
using TSQR.SoupKitchen.Domain.Aggregates.DonationAggregate;
using TSQR.SoupKitchen.Domain.Aggregates.EventAggregate;

namespace TSQR.SoupKitchen.Tests;

public class DonationTests
{
    [Fact]
    public void Create_RaisesDonationReceivedDomainEvent()
    {
        var result = Donation.Create(5, "Grace", "Bread", 6, null, 4);

        Assert.True(result.IsSuccess);
        var received = Assert.IsType<DonationReceivedDomainEvent>(Assert.Single(result.Value.DomainEvents));
        Assert.Equal(5, received.EventId.Value);
        Assert.Equal("Grace", received.DonorName);
        Assert.Equal("Bread", received.Item);
        Assert.Equal(6, received.Quantity);
        Assert.Equal(4, received.CommunityId);
    }

    [Fact]
    public void CorrectQuantity_RaisesDonationQuantityCorrectedDomainEventWithPreviousAndNewQuantity()
    {
        var donation = NewDonation();

        var result = donation.CorrectQuantity(9);

        Assert.True(result.IsSuccess);
        Assert.Equal(9, donation.Quantity);
        var corrected = Assert.IsType<DonationQuantityCorrectedDomainEvent>(Assert.Single(donation.DomainEvents));
        Assert.Equal(5, corrected.EventId.Value);
        Assert.Equal(31, corrected.DonationId.Value);
        Assert.Equal(6, corrected.PreviousQuantity);
        Assert.Equal(9, corrected.NewQuantity);
        Assert.Equal(4, corrected.CommunityId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void CorrectQuantity_NotPositive_ReturnsValidationErrorAndKeepsQuantityWithoutEvent(int quantity)
    {
        var donation = NewDonation();

        var result = donation.CorrectQuantity(quantity);

        Assert.True(result.IsFailure);
        var error = Assert.IsType<ValidationError>(result.Error);
        Assert.Equal("quantity", error.Code);
        Assert.Equal(6, donation.Quantity);
        Assert.Empty(donation.DomainEvents);
    }

    [Fact]
    public void Donation_IsAggregateRoot()
    {
        Assert.True(typeof(IAggregateRoot).IsAssignableFrom(typeof(Donation)));
        Assert.Equal(typeof(int), typeof(Donation).GetProperty(nameof(Donation.EventId))!.PropertyType);
        Assert.Equal(5, NewDonation().EventId);
    }

    private static Donation NewDonation()
    {
        var result = Donation.Create(5, "Grace", "Bread", 6, null, 4);
        Assert.True(result.IsSuccess);
        result.Value.SetAssignedId(new DonationId(31));
        result.Value.ClearDomainEvents();
        return result.Value;
    }
}
