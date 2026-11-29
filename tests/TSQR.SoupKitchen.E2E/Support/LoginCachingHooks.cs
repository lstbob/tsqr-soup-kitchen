using Reqnroll;

namespace TSQR.SoupKitchen.E2E.Support;

[Binding]
public sealed class LoginCachingHooks(ScenarioState state)
{
    [BeforeScenario(Order = 20000)]
    public void UseLoginCachingClient()
    {
        state.Api.Dispose();
        state.Api = new HttpClient(new LoginCachingHandler()) { BaseAddress = new Uri(E2EConfig.BaseUrl + "/") };
    }
}
