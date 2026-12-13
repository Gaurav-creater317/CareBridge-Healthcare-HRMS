using HealthcareManagement.Domain.Common;

namespace HealthcareManagement.Domain.Entities;

public class InsuranceDetail : BaseEntity
{
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;

    public string InsuranceProvider { get; set; } = string.Empty;
    public string PolicyNumber { get; set; } = string.Empty;
    public string PolicyHolderName { get; set; } = string.Empty;

    public ICollection<PreAuthorization> PreAuthorizations { get; set; } = new List<PreAuthorization>();
}
