using Employee.Application.Common.Interfaces.Organization.IRepository;
using Employee.Application.Common.Interfaces; // For IUnitOfWork
using Employee.Domain.Entities.HumanResource;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Employee.Infrastructure.BackgroundServices
{
  /// <summary>
  /// P2-FIX: Background Service with retry logic and configurable schedule.
  /// Checks and updates expired contracts.
  /// </summary>
  public class ContractExpirationBackgroundService : BackgroundService
  {
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ContractExpirationBackgroundService> _logger;
    private readonly TimeSpan _interval;
    private const int MaxRetries = 3;

    public ContractExpirationBackgroundService(
        IServiceProvider serviceProvider,
        ILogger<ContractExpirationBackgroundService> logger,
        IConfiguration configuration)
    {
      _serviceProvider = serviceProvider;
      _logger = logger;
      // P2-FIX: Configurable interval (default: 24 hours)
      var hours = configuration.GetValue<int>("BackgroundJobs:ContractExpirationIntervalHours", 24);
      _interval = TimeSpan.FromHours(hours);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
      _logger.LogInformation("Contract Expiration Background Service started. Interval: {Interval}h", _interval.TotalHours);

      while (!stoppingToken.IsCancellationRequested)
      {
        await ExecuteWithRetryAsync(stoppingToken);

        try
        {
          await Task.Delay(_interval, stoppingToken);
        }
        catch (OperationCanceledException)
        {
          break;
        }
      }

      _logger.LogInformation("Contract Expiration Background Service stopped.");
    }

    private async Task ExecuteWithRetryAsync(CancellationToken stoppingToken)
    {
      for (int attempt = 1; attempt <= MaxRetries; attempt++)
      {
        try
        {
          using var scope = _serviceProvider.CreateScope();
          var contractRepo = scope.ServiceProvider.GetRequiredService<IContractRepository>();

          var expiredContracts = await contractRepo.GetExpiredActiveContractsAsync(DateTime.UtcNow);

          if (expiredContracts.Any())
          {
            _logger.LogInformation("Found {Count} expired contracts. Updating status...", expiredContracts.Count);

            foreach (var contract in expiredContracts)
            {
              contract.Status = "Expired";
              contract.UpdatedAt = DateTime.UtcNow;
              await contractRepo.UpdateAsync(contract.Id, contract);
            }

            _logger.LogInformation("Successfully updated {Count} contracts to Expired.", expiredContracts.Count);
          }

          return; // Success — exit retry loop
        }
        catch (Exception ex) when (attempt < MaxRetries)
        {
          _logger.LogWarning(ex, "Contract expiration attempt {Attempt}/{Max} failed. Retrying in {Delay}s...",
              attempt, MaxRetries, attempt * 10);
          await Task.Delay(TimeSpan.FromSeconds(attempt * 10), stoppingToken);
        }
        catch (Exception ex)
        {
          _logger.LogError(ex, "Contract expiration failed after {Max} attempts.", MaxRetries);
        }
      }
    }
  }
}
