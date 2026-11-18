using Perfume.Application.Abstractions;
using Perfume.Application.Orders;
using Perfume.Application.Payments;

namespace Perfume.Web.Features.Payments;

/// <summary>
/// Online orders that are not paid within the payment window are cancelled and their stock is
/// returned, so abandoned checkouts can't lock products forever.
/// </summary>
public sealed class UnpaidOrderExpiryService : BackgroundService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<UnpaidOrderExpiryService> _logger;

    public UnpaidOrderExpiryService(IServiceScopeFactory scopes, ILogger<UnpaidOrderExpiryService> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

            using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
            do
            {
                await RunOnceAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // shutting down
        }
    }

    private async Task RunOnceAsync(CancellationToken ct)
    {
        try
        {
            var cutoff = DateTime.UtcNow - PaymentService.PaymentWindow;

            IReadOnlyList<string> numbers;
            using (var scope = _scopes.CreateScope())
            {
                var orders = scope.ServiceProvider.GetRequiredService<IOrderRepository>();
                numbers = await orders.GetExpiredUnpaidOnlineNumbersAsync(cutoff, 50, ct);
            }

            foreach (var number in numbers)
            {
                // One scope per order: a conflict on one never affects the others.
                using var scope = _scopes.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<OrderManagementService>();

                if (await service.CancelIfPaymentExpiredAsync(number, cutoff, ct))
                    _logger.LogInformation("Order {OrderNumber} cancelled: the online payment window expired", number);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Checking for unpaid orders failed.");
        }
    }
}
