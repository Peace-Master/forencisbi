namespace ForensicPlatform.Infrastructure.Configuration;

public class AnalyticsReportSettings
{
    public const string SectionName = "AnalyticsReports";

    public bool EmailAllUsersOnManualRun { get; set; } = true;
    public bool EmailAllUsersOnImport { get; set; } = true;
    public bool NotifyOnAllDataSources { get; set; } = true;
}
