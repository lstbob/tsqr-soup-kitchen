namespace TSQR.SoupKitchen.IntegrationTests.Support;

[CollectionDefinition(Name)]
public sealed class IntegrationCollection : ICollectionFixture<SoupKitchenApiFixture>
{
    public const string Name = "integration";
}
