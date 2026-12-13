namespace AdmissionService.NotificationService.Options;

public class SmtpOptions
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public bool UseSsl { get; set; }
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string FromEmail { get; set; } = "noreply@admission.local";
    public string FromName { get; set; } = "Admission System";
    public bool Enabled { get; set; } = true;
}
