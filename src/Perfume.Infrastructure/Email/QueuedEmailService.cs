using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Perfume.Application.Abstractions;

namespace Perfume.Infrastructure.Email;

internal sealed class QueuedEmailService : IEmailService
{
    private readonly EmailQueue _queue;
    private readonly ILogger<QueuedEmailService> _logger;

    public QueuedEmailService(EmailQueue queue, ILogger<QueuedEmailService> logger)
    {
        _queue = queue;
        _logger = logger;
    }

    public Task SendAsync(string toAddress, string subject, string htmlBody, string textBody, CancellationToken ct = default)
    {
        // Reject anything that is not a plain address (blocks header injection through line breaks, etc.).
        if (!MailAddress.TryCreate(toAddress, out var address) || address.Address != toAddress.Trim())
        {
            _logger.LogWarning("Skipped an e-mail because the recipient address was invalid.");
            return Task.CompletedTask;
        }

        var safeSubject = subject.Replace('\r', ' ').Replace('\n', ' ');

        if (!_queue.TryEnqueue(new EmailMessage(address.Address, safeSubject, htmlBody, textBody)))
            _logger.LogError("The e-mail queue is full; a message was dropped.");

        return Task.CompletedTask;
    }
}
