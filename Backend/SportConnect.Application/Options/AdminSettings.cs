namespace SportConnect.Application.Options;

public class AdminSettings
{
    public const string SectionName = "AdminSettings";

    public string DefaultAdminUsername { get; set; } = "admin";
    public string DefaultAdminEmail { get; set; } = "6351071014@st.utc2.edu.vn";
    public string DefaultAdminPassword { get; set; } = string.Empty;
    public bool RunAvatarMigration { get; set; } = false;
}
