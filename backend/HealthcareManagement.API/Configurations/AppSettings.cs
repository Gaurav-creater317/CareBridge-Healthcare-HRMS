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
    public string Provider { get; set; } = "Groq";
    public string? ApiKey { get; set; }
    public string BaseUrl { get; set; } = "https://api.groq.com/openai/v1";
    public string TextModel { get; set; } = "qwen/qwen3.8-27b";
    public string VisionModel { get; set; } = "qwen/qwen3.8-27b";
}

public class FileUploadSettings
{
    public string StoragePath { get; set; } = "App_Data/uploads";
}
