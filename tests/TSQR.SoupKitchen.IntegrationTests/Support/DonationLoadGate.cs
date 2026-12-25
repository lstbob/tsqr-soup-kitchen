namespace TSQR.SoupKitchen.IntegrationTests.Support;

public sealed class DonationLoadGate
{
    private readonly object sync = new();
    private TaskCompletionSource? release;
    private int parties;
    private int arrived;

    public void Arm(int expectedParties)
    {
        lock (sync)
        {
            parties = expectedParties;
            arrived = 0;
            release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }
    }

    public void Disarm()
    {
        lock (sync)
        {
            parties = 0;
            release = null;
        }
    }

    public async Task ArriveAsync(CancellationToken cancellationToken)
    {
        Task wait;
        lock (sync)
        {
            if (release is null)
                return;

            if (++arrived >= parties)
                release.TrySetResult();
            wait = release.Task;
        }

        await wait.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
    }
}
