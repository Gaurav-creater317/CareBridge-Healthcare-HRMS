using System.Text.Json.Serialization;
using CareBridge.HrmsService.Application.Interfaces;
using CareBridge.HrmsService.Application.Services;
using CareBridge.HrmsService.Infrastructure.Data;
using CareBridge.HrmsService.Infrastructure.Repositories;
using CareBridge.HrmsService.Infrastructure.Services;
using CareBridge.Shared.AI;
using CareBridge.Shared.Extensions;
using CareBridge.Shared.Middleware;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

DapperTypeHandlers.Register();
builder.Services.AddSingleton<IDbConnectionFactory, SqlConnectionFactory>();

builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IAttendanceRepository, AttendanceRepository>();
builder.Services.AddScoped<ILeaveRequestRepository, LeaveRequestRepository>();
builder.Services.AddScoped<ISalarySetupRepository, SalarySetupRepository>();
builder.Services.AddScoped<IPayrollRepository, PayrollRepository>();
builder.Services.AddScoped<IHrmsDashboardRepository, HrmsDashboardRepository>();

builder.Services.AddScoped<IEmployeeService, EmployeeService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<ILeaveRequestService, LeaveRequestService>();
builder.Services.AddScoped<ISalarySetupService, SalarySetupService>();
builder.Services.AddScoped<IPayrollService, PayrollService>();
builder.Services.AddScoped<IHrmsDashboardService, HrmsDashboardService>();

builder.Services.AddScoped<IPayslipPdfGenerator, PayslipPdfGeneratorService>();
builder.Services.AddHttpClient<GroqChatClient>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(45);
});
builder.Services.AddScoped<IHrmsAiAssistantService, HrmsAiAssistantService>();

builder.Services.AddHttpClient<IMlPredictionClient, MlPredictionClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ServiceUrls:MlService"] ?? "http://localhost:5107");
    client.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<IAbsenteeismPredictionAppService, AbsenteeismPredictionAppService>();

builder.Services.AddCareBridgeJwtAuthentication(builder.Configuration);
builder.Services.AddAuthorization();
builder.Services.AddCareBridgeSwagger(
    "CareBridge HrmsService API",
    "Dapper 2.1.100 HRMS microservice covering Employees, Attendance, Leaves, Salary Setup, Payroll, Payslip PDFs, Dashboard, and Groq AI HR Insights.");

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? ["http://localhost:5000", "http://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("ServiceCors", policy =>
    {
        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("ServiceCors");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var connectionFactory = services.GetRequiredService<IDbConnectionFactory>();
        await HrmsDbSeeder.SeedAsync(connectionFactory);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred while seeding CareBridge.HrmsService.");
    }
}

app.Run();
