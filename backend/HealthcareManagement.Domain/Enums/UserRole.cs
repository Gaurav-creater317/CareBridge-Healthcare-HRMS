namespace HealthcareManagement.Domain.Enums;

/// <summary>
/// Application roles recognized by the healthcare platform.
/// Note: Only FrontDesk features are implemented in the current phase;
/// Doctor, Patient, and Admin roles are defined for future extensibility.
/// </summary>
public enum UserRole
{
    Doctor = 1,
    Patient = 2,
    Admin = 3,
    FrontDesk = 4
}
