namespace HealthcareManagement.Application.DTOs.Dashboard;

public class FrontDeskDashboardDto
{
    public int TotalRegisteredPatients { get; set; }
    public int TodaysRegistrations { get; set; }
    public int PendingPreAuthorizations { get; set; }
    public int TotalPreAuthorizations { get; set; }
    public List<RecentPatientDto> RecentPatients { get; set; } = new();
    public List<DailyRegistrationStatDto> WeeklyRegistrations { get; set; } = new();
}

public class RecentPatientDto
{
    public int Id { get; set; }
    public string PatientCode { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public int Age { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class DailyRegistrationStatDto
{
    public string DateLabel { get; set; } = string.Empty;
    public int Count { get; set; }
}
