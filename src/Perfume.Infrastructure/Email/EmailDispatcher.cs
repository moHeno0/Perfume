using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Perfume.Infrastructure.Email;

/// <summary>Background worker that delivers queued e-mails one at a time.</summary>
internal sealed class EmailDispatcher : BackgroundService
{
    private readonly EmailQueue _queue;
    private readonly IEmailTransport _transport;
    private readonly ILogger<EmailDispatcher> _logger;

    public EmailDispatcher(EmailQueue queue, IEmailTransport transport, ILogger<EmailDispatcher> logger)
    {
        _queue = queue;
        _transport = transport;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var message in _queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    await _transport.SendAsync(message, stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // A failed send must never crash the app or leak details to the visitor.
                    _logger.LogError(ex, "Failed to deliver an e-mail.");
                }
            }
        }
        catch (OperationCanceledException)
        {
            // application is shutting down
        }
    }
}
