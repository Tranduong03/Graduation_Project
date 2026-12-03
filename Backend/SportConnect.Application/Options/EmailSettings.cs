namespace SportConnect.Application.Options;

public class EmailSettings
{
    public const string SectionName = "EmailSettings";

    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? FromEmail { get; set; }
    public bool EnableSsl { get; set; } = true;
}
