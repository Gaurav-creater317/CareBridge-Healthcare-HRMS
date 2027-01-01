using System.Net;
using System.Net.Http.Json;
using CareBridge.BillingService.Application.Interfaces;

namespace CareBridge.BillingService.Infrastructure.Clients;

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

    public async Task<InsuranceLookupDto?> EnsureInsuranceAsync(
        int patientId,
        string provider,
        string policyNumber,
        string policyHolderName,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            $"/api/internal/patients/{patientId}/insurance",
            new { insuranceProvider = provider, policyNumber, policyHolderName },
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<InsuranceLookupDto>(cancellationToken: cancellationToken);
    }

    public async Task<InsuranceLookupDto?> GetInsuranceByIdAsync(int insuranceId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"/api/internal/patients/insurance/{insuranceId}", cancellationToken);
            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<InsuranceLookupDto>(cancellationToken: cancellationToken);
        }
        catch
        {
            return null;
        }
    }
}

public class ClinicalInternalClient : IClinicalInternalClient
{
    private readonly HttpClient _httpClient;

    public ClinicalInternalClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<EncounterLookupDto?> GetEncounterByIdAsync(int encounterId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"/api/internal/clinical/encounters/{encounterId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<EncounterLookupDto>(cancellationToken: cancellationToken);
        }
        catch
        {
            return null;
        }
    }
}
