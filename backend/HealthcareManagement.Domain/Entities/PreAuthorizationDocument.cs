using HealthcareManagement.Domain.Common;

namespace HealthcareManagement.Domain.Entities;

public class PreAuthorizationDocument : BaseEntity
{
    public int PreAuthorizationId { get; set; }
    public PreAuthorization PreAuthorization { get; set; } = null!;

    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
}
