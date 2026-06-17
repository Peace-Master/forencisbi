namespace ForensicPlatform.Infrastructure.Configuration;

public class EmailSettings
{
    public const string SectionName = "Email";

    public bool Enabled { get; set; } = true;
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public bool UseStartTls { get; set; } = true;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "Forensic BI Tool";
    public string[] ExcludeRecipientDomains { get; set; } = ["forensic.local"];
    public string[] LiveNotificationSeverities { get; set; } = ["Warning", "Critical"];
}
