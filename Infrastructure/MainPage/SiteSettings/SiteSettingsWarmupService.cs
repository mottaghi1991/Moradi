using Application.MainPage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Infrastructure.MainPage;

public sealed class SiteSettingsWarmupService : IHostedService
{
    private readonly IServiceScopeFactory _scopeFactory;

    public SiteSettingsWarmupService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var getSettings = scope.ServiceProvider.GetRequiredService<IGetSiteSettingsUseCase>();
        await getSettings.ExecuteAsync();
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
