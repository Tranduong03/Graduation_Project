namespace SportConnect.Application.Options;

public class AdminSettings
{
    public const string SectionName = "AdminSettings";

    public string DefaultAdminUsername { get; set; } = "admin";
    public string DefaultAdminEmail { get; set; } = "admin@sportconnect.local";
    public string DefaultAdminPassword { get; set; } = string.Empty;
    public string? SecretKey { get; set; }
    public bool RunAvatarMigration { get; set; } = false;
}
