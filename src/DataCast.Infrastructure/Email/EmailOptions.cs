namespace DataCast.Infrastructure.Email;

// Without an SMTP host, emails are saved as .eml files in PickupFolder (open them in Outlook or a browser).
// SMTP user name and password belong in user secrets or environment variables, never in appsettings.
public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string FromAddress { get; set; } = "noreply@datacast.local";
    public string FromName { get; set; } = "DataCast";

    public string? SmtpHost { get; set; }
    public int SmtpPort { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string? UserName { get; set; }
    public string? Password { get; set; }

    // Relative paths resolve against the app's content root.
    public string PickupFolder { get; set; } = "storage/mail";

    // The site address used in email links; when empty, the address of the current request.
    public string? LinkBaseUrl { get; set; }
}
