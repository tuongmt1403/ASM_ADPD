namespace StudentManagement.Security;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "SIMS_University_Backend";
    public string Audience { get; set; } = "SIMS_University_Clients";
    public int ExpiresInMinutes { get; set; } = 120;
}
