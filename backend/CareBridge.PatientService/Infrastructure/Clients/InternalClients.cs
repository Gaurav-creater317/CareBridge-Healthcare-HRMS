using System.Net;
using System.Net.Http.Json;
using CareBridge.PatientService.Application.Interfaces;

namespace CareBridge.PatientService.Infrastructure.Clients;

public class IdentityInternalClient : IIdentityInternalClient
{
    private readonly HttpClient _httpClient;

    public IdentityInternalClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<IdentityUserDto?> GetUserByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"/api/internal/identity/users/{userId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
            response.EnsureSuccessStatusCode();
            return await response.Content.ReadFromJsonAsync<IdentityUserDto>(cancellationToken: cancellationToken);
        }
        catch
        {
            return null;
        }
    }

    public async Task<IdentityUserDto?> GetUserByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync(
                $"/api/internal/identity/users/by-username/{Uri.EscapeDataString(username)}",
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return null;
            }
            return await response.Content.ReadFromJsonAsync<IdentityUserDto>(cancellationToken: cancellationToken);
        }
        catch
        {
            return null;
        }
    }
}

public class BillingInternalClient : IBillingInternalClient
{
    private readonly HttpClient _httpClient;

    public BillingInternalClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    private sealed record PreAuthCountResponse(int PendingCount, int TotalCount);

    public async Task<(int PendingCount, int TotalCount)> GetPreAuthorizationCountsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync("/api/internal/billing/preauth-counts", cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return (0, 0);
            }
            var data = await response.Content.ReadFromJsonAsync<PreAuthCountResponse>(cancellationToken: cancellationToken);
            return data is null ? (0, 0) : (data.PendingCount, data.TotalCount);
        }
        catch
        {
            return (0, 0);
        }
    }
}
