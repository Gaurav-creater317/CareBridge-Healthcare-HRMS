using CareBridge.Shared.AI;
using System.Globalization;
using System.Text.Json;
using CareBridge.HrmsService.Application.DTOs.Dashboard;
using CareBridge.HrmsService.Application.Interfaces;

namespace CareBridge.HrmsService.Infrastructure.Services;

public class HrmsAiAssistantService : IHrmsAiAssistantService
{
    private readonly IHrmsDashboardService _dashboardService;
    private readonly GroqChatClient _groqClient;

    public HrmsAiAssistantService(
        IHrmsDashboardService dashboardService,
        GroqChatClient groqClient)
    {
        _dashboardService = dashboardService;
        _groqClient = groqClient;
    }

    public async Task<HrmsAiInsightsResponseDto> AnalyzeDashboardAsync(
        HrmsAiInsightsRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var summary = await _dashboardService.GetSummaryAsync(request.Date, cancellationToken);
        var cleanQuestion = string.IsNullOrWhiteSpace(request.Question) ? null : request.Question.Trim();

        var apiKey = _groqClient.ResolveApiKey();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return BuildLocalFallbackResponse(summary, cleanQuestion);
        }

        var metricsPayload = BuildMetricsSnapshot(summary);
        var snapshotJson = JsonSerializer.Serialize(metricsPayload);

        var systemPrompt = """
            You are an HRMS Executive Analytics AI Assistant for CareBridge Hospital.
            Analyze the provided live SQL Server HRMS summary JSON (fetched via Dapper ORM) and return ONLY a valid JSON object with these exact camelCase keys:
            {
              "overallStatus": "Healthy" | "AttentionNeeded" | "ActionRequired",
              "summary": "2 to 3 crisp sentences answering the admin's question using ONLY exact figures from the JSON",
              "highlights": ["3 to 4 short factual bullet points citing real metrics"],
              "recommendations": ["2 to 4 practical HR action items based on pending attendance, leaves, or payroll state"]
            }
            Rules:
            - Never invent employee names, dates, or financial numbers not present in the provided JSON.
            - Use INR / â‚¹ formatting when mentioning payroll amounts.
            - Distinguish clearly between NotMarked and Absent attendance counts.
            - Return valid JSON only with no markdown fences.
            """;

        var userPrompt = cleanQuestion is null
            ? $"Provide an executive HR briefing for today's live HRMS metrics:\n\n{snapshotJson}"
            : $"Admin question: {cleanQuestion}\n\nLive SQL Server HRMS metrics:\n\n{snapshotJson}";

        var initialModel = _groqClient.GetConfiguredTextModel();
        var (contentJson, modelUsed) = await _groqClient.SendJsonChatAsync(
            model => new
            {
                model,
                temperature = 0.2,
                response_format = new { type = "json_object" },
                messages = new object[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = userPrompt }
                }
            },
            isVision: false,
            initialModel: initialModel,
            apiKey: apiKey,
            cancellationToken: cancellationToken);

        var response = ParseGroqResponse(contentJson, summary.BusinessDate, cleanQuestion);
        response.ProviderModel = $"Groq AI Agent ({modelUsed})";
        response.IsFallbackMode = false;
        response.GeneratedAtUtc = DateTime.UtcNow;
        return response;
    }

    private static object BuildMetricsSnapshot(HrmsDashboardSummaryDto summary)
    {
        return new
        {
            businessDate = summary.BusinessDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            summary.IsHolidayToday,
            summary.HolidayName,
            summary.IsWeeklyOffToday,
            employees = summary.EmployeeSummary,
            todayAttendance = summary.TodayAttendanceSummary,
            departments = summary.DepartmentAttendanceSummary.Select(d => new
            {
                d.DepartmentName,
                d.TotalEmployees,
                d.Present,
                d.HalfDay,
                d.Absent,
                d.OnLeave,
                d.NotMarked
            }),
            pendingLeaves = new
            {
                summary.PendingLeaveSummary.TotalPending,
                recentRequests = summary.PendingLeaveSummary.RecentRequests.Select(l => new
                {
                    l.EmployeeCode,
                    l.EmployeeName,
                    l.DepartmentName,
                    l.LeaveType,
                    fromDate = l.FromDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    toDate = l.ToDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                })
            },
            latestPayroll = summary.LatestPayrollSummary is null
                ? null
                : new
                {
                    summary.LatestPayrollSummary.PayrollMonth,
                    summary.LatestPayrollSummary.Status,
                    summary.LatestPayrollSummary.TotalEmployees,
                    summary.LatestPayrollSummary.GrossPayroll,
                    summary.LatestPayrollSummary.TotalDeductions,
                    summary.LatestPayrollSummary.NetPay
                },
            attentionAlerts = summary.AttentionAlerts.Select(a => new
            {
                a.Title,
                a.Description,
                a.Type
            })
        };
    }

    private static HrmsAiInsightsResponseDto ParseGroqResponse(
        string json,
        DateOnly businessDate,
        string? questionAsked)
    {
        var result = new HrmsAiInsightsResponseDto
        {
            BusinessDate = businessDate,
            QuestionAsked = questionAsked
        };

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return result;
            }

            if (root.TryGetProperty("overallStatus", out var statusProp) && statusProp.ValueKind == JsonValueKind.String)
            {
                var status = statusProp.GetString()?.Trim();
                result.OverallStatus = status is "Healthy" or "AttentionNeeded" or "ActionRequired"
                    ? status
                    : "AttentionNeeded";
            }

            if (root.TryGetProperty("summary", out var summaryProp) && summaryProp.ValueKind == JsonValueKind.String)
            {
                result.Summary = summaryProp.GetString()?.Trim() ?? string.Empty;
            }

            result.Highlights = ReadStringArray(root, "highlights");
            result.Recommendations = ReadStringArray(root, "recommendations");
        }
        catch (JsonException)
        {
            result.OverallStatus = "AttentionNeeded";
            result.Summary = "Groq AI returned an unstructured response. Please try again.";
        }

        return result;
    }

    private static List<string> ReadStringArray(JsonElement root, string propertyName)
    {
        var list = new List<string>();
        if (!root.TryGetProperty(propertyName, out var arrProp) || arrProp.ValueKind != JsonValueKind.Array)
        {
            return list;
        }

        foreach (var item in arrProp.EnumerateArray())
        {
            if (item.ValueKind == JsonValueKind.String)
            {
                var value = item.GetString()?.Trim();
                if (!string.IsNullOrWhiteSpace(value))
                {
                    list.Add(value);
                }
            }
        }

        return list;
    }

    private static HrmsAiInsightsResponseDto BuildLocalFallbackResponse(
        HrmsDashboardSummaryDto summary,
        string? questionAsked)
    {
        var emp = summary.EmployeeSummary;
        var att = summary.TodayAttendanceSummary;
        var leaves = summary.PendingLeaveSummary;
        var payroll = summary.LatestPayrollSummary;

        var status = summary.AttentionAlerts.Any(a => a.Type.Equals("Warning", StringComparison.OrdinalIgnoreCase))
            ? "ActionRequired"
            : summary.AttentionAlerts.Count > 0 ? "AttentionNeeded" : "Healthy";

        var highlights = new List<string>
        {
            $"Workforce: {emp.ActiveEmployees} active of {emp.TotalEmployees} total employees ({emp.InactiveEmployees} inactive).",
            $"Attendance ({summary.BusinessDate:yyyy-MM-dd}): {att.Present} Present, {att.HalfDay} Half-Day, {att.OnLeave} On Leave, {att.Absent} Absent, {att.NotMarked} Not Marked.",
            $"Leave Queue: {leaves.TotalPending} pending leave request(s) awaiting Admin review."
        };

        if (payroll is not null)
        {
            highlights.Add($"Latest Payroll ({payroll.PayrollMonth} - {payroll.Status}): Net Pay â‚¹{payroll.NetPay:N2} across {payroll.TotalEmployees} employee(s).");
        }
        else
        {
            highlights.Add("Payroll: No payroll run has been generated yet.");
        }

        var recommendations = summary.AttentionAlerts.Count > 0
            ? summary.AttentionAlerts.Select(a => $"{a.Title}: {a.Description}").ToList()
            : ["All attendance, leave approvals, and payroll checks look up to date."];

        var summaryText = questionAsked is null
            ? $"Snapshot for {summary.BusinessDate:yyyy-MM-dd}: {emp.ActiveEmployees} active staff, {att.NotMarked} attendance entries not yet marked, and {leaves.TotalPending} pending leave request(s)."
            : $"Local fallback summary for '{questionAsked}': {emp.ActiveEmployees} active staff, {att.Present + att.HalfDay} present today, {att.NotMarked} not marked, {leaves.TotalPending} pending leaves.";

        return new HrmsAiInsightsResponseDto
        {
            BusinessDate = summary.BusinessDate,
            QuestionAsked = questionAsked,
            OverallStatus = status,
            Summary = summaryText,
            Highlights = highlights,
            Recommendations = recommendations,
            ProviderModel = "Local HR Rule Assistant (Fallback Mode - No Groq API Key)",
            IsFallbackMode = true,
            GeneratedAtUtc = DateTime.UtcNow
        };
    }
}
