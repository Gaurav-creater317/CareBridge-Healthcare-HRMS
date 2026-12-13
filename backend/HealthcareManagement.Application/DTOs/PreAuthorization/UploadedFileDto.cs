namespace HealthcareManagement.Application.DTOs.PreAuthorization;

/// <summary>
/// Framework-agnostic representation of an uploaded file passed from API controller to Application service.
/// </summary>
public class UploadedFileDto
{
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Length { get; set; }
    public Stream Content { get; set; } = Stream.Null;
}
