using HealthcareManagement.Application.Interfaces;
using HealthcareManagement.Application.Services;
using HealthcareManagement.Infrastructure.Data;
using HealthcareManagement.Infrastructure.Repositories;
using HealthcareManagement.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

namespace HealthcareManagement.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        DapperTypeHandlers.Register();
        services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();

        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IPatientRepository, PatientRepository>();
        services.AddScoped<IPreAuthorizationRepository, PreAuthorizationRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<IAttendanceRepository, AttendanceRepository>();
        services.AddScoped<ILeaveRequestRepository, LeaveRequestRepository>();
        services.AddScoped<ISalarySetupRepository, SalarySetupRepository>();
        services.AddScoped<IPayrollRepository, PayrollRepository>();
        services.AddScoped<IHrmsDashboardRepository, HrmsDashboardRepository>();

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IPatientService, PatientService>();
        services.AddScoped<IPreAuthorizationService, PreAuthorizationService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<IAttendanceService, AttendanceService>();
        services.AddScoped<ILeaveRequestService, LeaveRequestService>();
        services.AddScoped<ISalarySetupService, SalarySetupService>();
        services.AddScoped<IPayrollService, PayrollService>();
        services.AddScoped<IHrmsDashboardService, HrmsDashboardService>();

        services.AddScoped<IPasswordHasher, PasswordHasherService>();
        services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<IPayslipPdfGenerator, PayslipPdfGeneratorService>();
        services.AddHttpClient<GroqChatClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(45);
        });
        services.AddScoped<IAiDocumentExtractorService, AiDocumentExtractorService>();
        services.AddScoped<IHrmsAiAssistantService, HrmsAiAssistantService>();

        return services;
    }
}
