namespace ServiceA.Authentication;

public class JwtSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = "SCM-4052";
    public string Audience { get; set; } = "SCM-4052-Clients";
    public int ExpiryMinutes { get; set; } = 60;
}