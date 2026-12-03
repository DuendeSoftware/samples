using Aspire.Hosting;
using Aspire.Hosting.Testing;
using Xunit;

namespace Spaces.PlaywrightTests.Infrastructure;

public class SpacesFixture : IAsyncLifetime
{
    private DistributedApplication? _app;

    public string BaseUrl => "https://localhost:5001";

    public async ValueTask InitializeAsync()
    {
        var builder = await DistributedApplicationTestingBuilder.CreateAsync<Projects.AppHost>();
        _app = await builder.BuildAsync();
        await _app.StartAsync();
        await _app.ResourceNotifications.WaitForResourceHealthyAsync("Spaces");

        // "Healthy" above reflects the process having started, not that Kestrel is
        // accepting HTTPS connections yet (seeding runs before app.Run()).
        // Poll until the app actually responds.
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
