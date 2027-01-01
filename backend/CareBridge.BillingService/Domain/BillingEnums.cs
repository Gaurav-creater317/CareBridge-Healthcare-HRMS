namespace CareBridge.BillingService.Domain.Enums;

public enum PreAuthorizationStatus
{
    Pending = 1,
    Approved = 2,
    Denied = 3
}

public enum ClaimStatus
{
    Submitted = 1,
    InProcess = 2,
    Paid = 3,
    Denied = 4
}

public enum PaymentMethod
{
    InsurancePayer = 1,
    PatientCard = 2,
    ACH = 3,
    Check = 4
}
