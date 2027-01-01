using System.Net;
using System.Net.Http.Json;
using CareBridge.ClinicalService.Application.Interfaces;

namespace CareBridge.ClinicalService.Infrastructure.Clients;

public class PatientInternalClient : IPatientInternalClient
{
    private readonly HttpClient _httpClient;

    public PatientInternalClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<PatientLookupDto?> GetPatientByIdAsync(int patientId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"/api/internal/patients/{patientId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<PatientLookupDto>(cancellationToken: cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<PatientLookupDto?> GetPatientByUserIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"/api/internal/patients/by-user/{userId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<PatientLookupDto>(cancellationToken: cancellationToken);
        }
        catch
        {
            return null;
        }
    }
}

public class IdentityInternalClient : IIdentityInternalClient
{
    private readonly HttpClient _httpClient;

    public IdentityInternalClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IdentityUserLookupDto?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"/api/internal/identity/users/{userId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<IdentityUserLookupDto>(cancellationToken: cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<List<IdentityUserLookupDto>> GetUsersByRoleAsync(string role, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"/api/internal/identity/users/by-role/{Uri.EscapeDataString(role)}", cancellationToken);
            if (!response.IsSuccessStatusCode) return new List<IdentityUserLookupDto>();
            return await response.Content.ReadFromJsonAsync<List<IdentityUserLookupDto>>(cancellationToken: cancellationToken) ?? new List<IdentityUserLookupDto>();
        }
        catch
        {
            return new List<IdentityUserLookupDto>();
        }
    }
}

public class AppointmentInternalClient : IAppointmentInternalClient
{
    private readonly HttpClient _httpClient;

    public AppointmentInternalClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<AppointmentLookupDto?> GetAppointmentByIdAsync(int appointmentId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"/api/internal/appointments/{appointmentId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<AppointmentLookupDto>(cancellationToken: cancellationToken);
        }
        catch
        {
            return null;
        }
    }
}
