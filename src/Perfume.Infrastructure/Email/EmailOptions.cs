namespace Perfume.Infrastructure.Email;

public sealed class EmailOptions
{
    /// <summary>"Log" (development: messages are written to the console) or "Smtp".</summary>
    public string Mode { get; set; } = "Log";

    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;

    /// <summary>true = implicit TLS (usually port 465); false = STARTTLS (usually port 587).</summary>
    public bool UseSsl { get; set; }

    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "Perfume";
}
