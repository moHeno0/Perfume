namespace Perfume.Application.Abstractions;

/// <summary>
/// Queues an e-mail for delivery and returns immediately, so response time never depends on the
/// mail server (and can't reveal whether an address exists).
/// </summary>
public interface IEmailService
{
    Task SendAsync(string toAddress, string subject, string htmlBody, string textBody, CancellationToken ct = default);
}
