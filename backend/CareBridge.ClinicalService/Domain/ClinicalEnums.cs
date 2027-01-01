namespace CareBridge.ClinicalService.Domain.Enums;

public enum EncounterStatus
{
    Open = 1,
    Roomed = 2,
    InProgress = 3,
    Completed = 4
}

public enum SoapNoteStatus
{
    Draft = 1,
    Signed = 2
}

public enum PrescriptionStatus
{
    Pending = 1,
    Sent = 2,
    Dispensed = 3,
    Cancelled = 4
}
