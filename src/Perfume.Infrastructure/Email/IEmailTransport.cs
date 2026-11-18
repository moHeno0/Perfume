namespace Perfume.Infrastructure.Email;

internal interface IEmailTransport
{
    Task SendAsync(EmailMessage message, CancellationToken ct);
}
