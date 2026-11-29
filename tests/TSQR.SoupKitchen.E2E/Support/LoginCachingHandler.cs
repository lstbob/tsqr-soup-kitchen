using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace TSQR.SoupKitchen.E2E.Support;

public sealed class LoginCachingHandler() : DelegatingHandler(new HttpClientHandler())
{
    private const string LoginPath = "/api/auth/login";
    private const int MaxAttempts = 4;

    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(2);
    private static readonly Dictionary<string, (string Body, DateTime StoredAt)> CachedBodies = new();

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (request.Method != HttpMethod.Post || request.RequestUri?.AbsolutePath != LoginPath || request.Content is null)
        {
            return await base.SendAsync(request, cancellationToken);
        }

        var requestBody = await request.Content.ReadAsStringAsync(cancellationToken);
        await Gate.WaitAsync(cancellationToken);
        try
        {
            if (CachedBodies.TryGetValue(requestBody, out var cached) && DateTime.UtcNow - cached.StoredAt < CacheLifetime)
            {
                return Ok(cached.Body);
            }

            for (var attempt = 1; ; attempt++)
            {
                using var login = new HttpRequestMessage(HttpMethod.Post, request.RequestUri)
                {
                    Content = new StringContent(requestBody, Encoding.UTF8, "application/json")
                };
                var response = await base.SendAsync(login, cancellationToken);
                if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt < MaxAttempts)
                {
                    var wait = WaitTime(response.Headers.RetryAfter);
                    response.Dispose();
                    await Task.Delay(wait, cancellationToken);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    return response;
                }

                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                response.Dispose();
                CachedBodies[requestBody] = (body, DateTime.UtcNow);
                return Ok(body);
            }
        }
        finally
        {
            Gate.Release();
        }
    }

    private static TimeSpan WaitTime(RetryConditionHeaderValue? retryAfter)
    {
        var wait = retryAfter?.Delta ?? TimeSpan.FromSeconds(10);
        return wait > TimeSpan.FromSeconds(60) ? TimeSpan.FromSeconds(60) : wait;
    }

    private static HttpResponseMessage Ok(string body) =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
}
