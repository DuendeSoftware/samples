using Aspire.Hosting;
using Aspire.Hosting.Testing;
using Xunit;

namespace SpacesAccountLockout.PlaywrightTests.Infrastructure;

public class SpacesAccountLockoutFixture : IAsyncLifetime
{
    private DistributedApplication? _app;

    public string BaseUrl => "https://localhost:5001";

    public async ValueTask InitializeAsync()
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.AppHost>();
        _app = await builder.BuildAsync();
        await _app.StartAsync();
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("SpacesAccountLockout");

        // "Healthy" above reflects the process having started, not that Kestrel has
        // finished accepting HTTPS connections yet (this sample's seed step - several
        // spaces, each with multiple users/clients/IdPs - runs before app.Run(), so
        // there's a short window after the resource is reported healthy but before
        // the port actually accepts connections). Poll until the app responds.
        using var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
        };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(5) };

        var deadline = DateTime.UtcNow.AddSeconds(60);
        Exception? lastError = null;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                using var response = await client.GetAsync(BaseUrl);
                if (response.IsSuccessStatusCode)
                {
                    return;
                }
            }
            catch (Exception ex)
            {
                lastError = ex;
            }

            await Task.Delay(250);
        }

        throw new TimeoutException($"App at {BaseUrl} did not become ready in time.", lastError);
    }

    public async ValueTask DisposeAsync()
    {
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }
    }
}
