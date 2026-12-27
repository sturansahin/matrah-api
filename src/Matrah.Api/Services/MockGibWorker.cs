using Matrah.Application.Documents;

namespace Matrah.Api.Services;

public sealed class MockGibWorker(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<MockGibWorker> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("MockGib:AutoAdvance", true))
            return;

        var delay = TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue("MockGib:StepSeconds", 12), 1, 300));
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(2));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            try
            {
                using var scope = scopes.CreateScope();
                var store = scope.ServiceProvider.GetRequiredService<IMockGibStore>();
                var jobs = await store.DueAsync(DateTime.UtcNow - delay, stoppingToken);
                foreach (var job in jobs)
                {
                    using var jobScope = scopes.CreateScope();
                    var service = jobScope.ServiceProvider.GetRequiredService<MockGibService>();
                    await service.AdvanceAsync(job.CompanyId, job.EnvelopeId, job.StatusCode, stoppingToken);
                }
                var inbox = scope.ServiceProvider.GetRequiredService<IMockInboxStore>();
                foreach (var job in await inbox.ExpiredAsync(DateTime.UtcNow, stoppingToken))
                {
                    using var jobScope = scopes.CreateScope();
                    var service = jobScope.ServiceProvider.GetRequiredService<MockInboxService>();
                    await service.AcceptExpiredAsync(job.CompanyId, job.Id, stoppingToken);
                }
            }
            catch (Exception error) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning(error, "Mock GİB zarf kuyruğu sonraki çevrimde yeniden denenecek.");
            }
        }
    }
}
