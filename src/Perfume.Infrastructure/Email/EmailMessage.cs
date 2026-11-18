namespace Perfume.Infrastructure.Email;

internal sealed record EmailMessage(string To, string Subject, string Html, string Text);
