namespace HealthcareManagement.API.Configurations;

public class JwtSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 480;
}

public class AiServiceSettings
{
    public string Provider { get; set; } = "Fallback";
    public string? ApiKey { get; set; }
}

public class FileUploadSettings
{
    public string StoragePath { get; set; } = "App_Data/uploads";
}
