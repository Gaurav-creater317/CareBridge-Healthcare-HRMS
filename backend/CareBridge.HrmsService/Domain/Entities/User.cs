using CareBridge.Shared.Models;

namespace CareBridge.HrmsService.Domain.Entities;

public class User : BaseEntity
{
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
}
