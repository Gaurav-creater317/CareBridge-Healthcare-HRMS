using CareBridge.Shared.Models;

namespace CareBridge.IdentityService.Domain.Entities;

public class PracticeSetting : BaseEntity
{
    public string PracticeName { get; set; } = "CareBridge Family Medicine";
    public string Specialty { get; set; } = "Primary Care & Multispecialty";
    public string? Phone { get; set; } = "(512) 555-0190";
    public string? Email { get; set; } = "contact@carebridge.local";
    public string? Address { get; set; } = "450 Medical Parkway, Suite 200";
    public string? City { get; set; } = "Austin";
    public string? State { get; set; } = "Texas";
    public string? PostalCode { get; set; } = "78701";
    public string Country { get; set; } = "United States";
    public string TimeZone { get; set; } = "America/Chicago";
    public string ClinicalInteropStatus { get; set; } = "Demo Only (FHIR R4 / HL7 Planned)";
    public string ClearinghouseStatus { get; set; } = "Not Connected";
    public bool IsActive { get; set; } = true;
}
