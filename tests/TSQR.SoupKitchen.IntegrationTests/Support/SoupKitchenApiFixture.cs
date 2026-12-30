using System.Net.Http.Headers;
using DotNet.Testcontainers.Containers;
using TSQR.Common.Authorization;
using Testcontainers.PostgreSql;

namespace TSQR.SoupKitchen.IntegrationTests.Support;

public sealed class SoupKitchenApiFixture : IAsyncLifetime
{
    private const string Database = "tsqr_soup_kitchen";
    private const string User = "tsqr";
    private const string ConnectionVariable = "ConnectionStrings__DefaultConnection";
    private const string PublicKeyVariable = "Jwt__PublicKeyBase64";

    private static int communityCounter = 10000;

    private PostgreSqlContainer? container;
    private SoupKitchenApiFactory? factory;
    private string? previousConnection;
    private string? previousPublicKey;

    public RowVersionBumpSwitch Bump { get; } = new();

    public DonationLoadGate DonationGate { get; } = new();

    public DonationLoadGate VolunteerGate { get; } = new();

    public string ConnectionString { get; private set; } = string.Empty;

    public static int NextCommunityId() => Interlocked.Increment(ref communityCounter);

    public async Task InitializeAsync()
    {
        container = new PostgreSqlBuilder("postgres:16")
            .WithDatabase(Database)
            .WithUsername(User)
            .WithPassword("integration-test-only")
            .Build();
        await container.StartAsync();

        foreach (var path in InfraScripts.Resolve())
        {
            var fileName = Path.GetFileName(path);
            var target = "/tmp/" + fileName;
            await container.CopyAsync(await File.ReadAllBytesAsync(path), target);
            var result = await container.ExecAsync(
                ["psql", "-v", "ON_ERROR_STOP=1", "-U", User, "-d", Database, "-f", target]);
            if (result.ExitCode != 0)
                throw new InvalidOperationException($"Script '{fileName}' failed: {result.Stderr}");
        }

        var connectionString = container.GetConnectionString();
        ConnectionString = connectionString;
        previousConnection = Environment.GetEnvironmentVariable(ConnectionVariable);
        previousPublicKey = Environment.GetEnvironmentVariable(PublicKeyVariable);
        Environment.SetEnvironmentVariable(ConnectionVariable, connectionString);
        Environment.SetEnvironmentVariable(PublicKeyVariable, TestTokens.PublicKeyBase64);

        factory = new SoupKitchenApiFactory(connectionString, Bump, DonationGate, VolunteerGate);
    }

    public HttpClient CreateClient(int? communityId, string[]? permissions = null, string? audience = null)
    {
        var client = CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            TestTokens.Create(communityId, permissions, audience));
        return client;
    }

    public HttpClient CreateManagerClient(int? communityId) =>
        CreateClient(communityId, [Permissions.SoupKitchenManage]);

    public HttpClient CreateAnonymousClient() => factory!.CreateClient();

    public async Task DisposeAsync()
    {
        if (factory is not null)
            await factory.DisposeAsync();
        if (container is not null)
            await container.DisposeAsync();

        Environment.SetEnvironmentVariable(ConnectionVariable, previousConnection);
        Environment.SetEnvironmentVariable(PublicKeyVariable, previousPublicKey);
    }
}
