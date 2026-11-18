using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Perfume.Infrastructure.Email;

/// <summary>
/// Development transport: prints the e-mail (including its links) to the console so the whole
/// flow can be tested without a mail server. In any other environment nothing sensitive is logged.
/// </summary>
internal sealed class LogEmailTransport : IEmailTransport
{
    private readonly ILogger<LogEmailTransport> _logger;
    private readonly IHostEnvironment _environment;

    public LogEmailTransport(ILogger<LogEmailTransport> logger, IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        if (_environment.IsDevelopment())
        {
            _logger.LogInformation(
                "\n==================== E-MAIL (log mode) ====================\nTo: {To}\nSubject: {Subject}\n\n{Text}\n===========================================================",
                message.To, message.Subject, message.Text);
        }
        else
        {
            _logger.LogWarning("E-mail transport is in Log mode outside Development: a message was NOT delivered. Configure Email:Mode=Smtp.");
        }

        return Task.CompletedTask;
    }
}
