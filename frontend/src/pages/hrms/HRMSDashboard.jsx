import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  AlertTriangle,
  ArrowRight,
  Bot,
  Building2,
  CalendarCheck,
  CalendarOff,
  CheckCircle2,
  Clock,
  FileText,
  Info,
  Loader2,
  RefreshCw,
  SlidersHorizontal,
  Sparkles,
  UserCheck,
  Users,
  Wallet,
} from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import dashboardService from '../../services/dashboardService';
import { getApiErrorMessage } from '../../services/api';
import { formatDate, formatDateTime, getTodayIsoDate } from '../../utils/dateUtils';
import StatCard from '../../components/common/StatCard';
import StatusBadge from '../../components/common/StatusBadge';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';

const MONTH_NAMES = [
  'January',
  'February',
  'March',
  'April',
  'May',
  'June',
  'July',
  'August',
  'September',
  'October',
  'November',
  'December',
];

export default function HRMSDashboard() {
  const { user } = useAuth();
  const [summary, setSummary] = useState(null);
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState('');
  const [aiQuestion, setAiQuestion] = useState('');
  const [aiInsights, setAiInsights] = useState(null);
  const [aiLoading, setAiLoading] = useState(false);
  const [aiError, setAiError] = useState('');

  const handleGenerateAiInsights = async (customQuestion = null) => {
    const questionText = customQuestion !== null ? customQuestion : aiQuestion;
    if (customQuestion !== null) {
      setAiQuestion(customQuestion);
    }

    setAiLoading(true);
    setAiError('');
    try {
      const data = await dashboardService.getHrmsAiInsights({
        date: getTodayIsoDate(),
        question: questionText.trim() || null,
      });
      setAiInsights(data);
    } catch (err) {
      setAiError(getApiErrorMessage(err, 'Failed to generate AI HR insights.'));
    } finally {
      setAiLoading(false);
    }
  };

  const fetchSummary = useCallback(async (isManualRefresh = false) => {
    if (isManualRefresh) {
      setRefreshing(true);
    } else {
      setLoading(true);
    }
    setError('');
    try {
      const data = await dashboardService.getHrmsSummary(getTodayIsoDate());
      setSummary(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load HRMS dashboard summary.'));
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, []);

  useEffect(() => {
    fetchSummary(false);
  }, [fetchSummary]);

  if (loading) {
    return <LoadingSpinner label="Loading HRMS Dashboard..." />;
  }

  if (error && !summary) {
    return (
      <ErrorState
        title="HRMS Dashboard Unavailable"
        message={error}
        onRetry={() => fetchSummary(false)}
      />
    );
  }

  const emp = summary?.employeeSummary || {
    totalEmployees: 0,
    activeEmployees: 0,
    inactiveEmployees: 0,
  };
  const att = summary?.todayAttendanceSummary || {
    present: 0,
    halfDay: 0,
    lateArrivals: 0,
    absent: 0,
    onLeave: 0,
    notMarked: 0,
  };
  const departments = summary?.departmentAttendanceSummary || [];
  const pendingLeaves = summary?.pendingLeaveSummary || {
    totalPending: 0,
    recentRequests: [],
  };
  const payroll = summary?.latestPayrollSummary || null;
  const alerts = summary?.attentionAlerts || [];

  const quickActions = [
    {
      title: 'Manage Employees',
      description: 'Add, search, edit, or activate hospital staff records.',
      to: '/hrms/employees',
      icon: Users,
      color: 'bg-teal-50 text-teal-600',
    },
    {
      title: 'View Attendance',
      description: 'Record punches, overrides, monthly views, and CSV import.',
      to: '/hrms/attendance',
      icon: CalendarCheck,
      color: 'bg-emerald-50 text-emerald-600',
    },
    {
      title: 'Review Leave Requests',
      description: 'Submit and approve/reject employee leave requests.',
      to: '/hrms/leaves',
      icon: CalendarOff,
      color: 'bg-amber-50 text-amber-600',
    },
    {
      title: 'Open Salary Setup',
      description: 'Configure earnings percentages, statutory rules, and gross pay.',
      to: '/hrms/salary-setup',
      icon: SlidersHorizontal,
      color: 'bg-sky-50 text-sky-600',
    },
    {
      title: 'Open Payroll',
      description: 'Generate monthly payroll and advance Draft to Disbursed.',
      to: '/hrms/payroll',
      icon: Wallet,
      color: 'bg-blue-50 text-blue-600',
    },
    {
      title: 'View Payslips',
      description: 'Search, inspect, print, and download employee PDF payslips.',
      to: '/hrms/payroll',
      icon: FileText,
      color: 'bg-indigo-50 text-indigo-600',
    },
  ];

  const payrollPeriodTitle = payroll
    ? `${MONTH_NAMES[payroll.month - 1] || payroll.month} ${payroll.year}`
    : '';

  return (
    <div className="space-y-6">
      <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-xs flex flex-col lg:flex-row lg:items-center justify-between gap-4">
        <div>
          <div className="flex flex-wrap items-center gap-2">
            <h2 className="text-xl font-bold text-slate-900">
              Welcome back, {user?.fullName || 'HRMS Administrator'}
            </h2>
            {summary?.isHolidayToday && (
              <span className="px-2.5 py-0.5 rounded-full text-xs font-semibold bg-violet-50 text-violet-700 border border-violet-200">
                Holiday: {summary.holidayName}
              </span>
            )}
            {summary?.isWeeklyOffToday && !summary?.isHolidayToday && (
              <span className="px-2.5 py-0.5 rounded-full text-xs font-semibold bg-slate-100 text-slate-700 border border-slate-200">
                Weekly Off (Sunday)
              </span>
            )}
          </div>
          <p className="text-sm text-slate-500 mt-1">
            Business Date: <span className="font-medium text-slate-700">{formatDate(summary?.businessDate)}</span>
            {summary?.generatedAtUtc && (
              <> · Last Updated: <span className="font-medium text-slate-700">{formatDateTime(summary.generatedAtUtc)}</span></>
            )}
          </p>
        </div>

        <button
          type="button"
          disabled={refreshing}
          onClick={() => fetchSummary(true)}
          className="inline-flex items-center gap-2 px-4 py-2 rounded-lg border border-slate-300 bg-white text-slate-700 text-sm font-semibold hover:bg-slate-50 disabled:opacity-60 cursor-pointer self-start lg:self-auto"
        >
          <RefreshCw className={`w-4 h-4 text-teal-600 ${refreshing ? 'animate-spin' : ''}`} />
          {refreshing ? 'Refreshing...' : 'Refresh Data'}
        </button>
      </div>

      {error && (
        <div className="p-3.5 rounded-xl bg-red-50 border border-red-200 text-xs text-red-800">
          {error}
        </div>
      )}

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <StatCard
          title="Total Employees"
          value={emp.totalEmployees}
          subtitle={`${emp.activeEmployees} active · ${emp.inactiveEmployees} inactive`}
          icon={Users}
          accent="blue"
        />
        <StatCard
          title="Present Today"
          value={att.present + att.halfDay}
          subtitle={`${att.lateArrivals} late arrival(s) · ${att.halfDay} half-day`}
          icon={UserCheck}
          accent="emerald"
        />
        <StatCard
          title="Pending Leave Requests"
          value={pendingLeaves.totalPending}
          subtitle={`${att.onLeave} staff on approved leave today`}
          icon={CalendarOff}
          accent="amber"
        />
        <StatCard
          title="Latest Net Payroll"
          value={payroll ? `₹${Number(payroll.netPay).toLocaleString('en-IN')}` : 'No Runs'}
          subtitle={payroll ? `${payrollPeriodTitle} (${payroll.status})` : 'Generate first payroll'}
          icon={Wallet}
          accent="sky"
        />
      </div>

      <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-xs space-y-4">
        <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-3">
          <div className="flex items-start gap-3">
            <div className="w-10 h-10 rounded-xl bg-teal-50 text-teal-700 border border-teal-200 flex items-center justify-center shrink-0">
              <Bot className="w-5 h-5" />
            </div>
            <div>
              <div className="flex flex-wrap items-center gap-2">
                <h3 className="text-sm font-bold text-slate-900">AI HR Insights Assistant</h3>
                {aiInsights && (
                  <span
                    className={`px-2.5 py-0.5 rounded-full text-xs font-semibold border ${
                      aiInsights.isFallbackMode
                        ? 'bg-amber-50 text-amber-800 border-amber-200'
                        : 'bg-emerald-50 text-emerald-700 border-emerald-200'
                    }`}
                  >
                    {aiInsights.providerModel}
                  </span>
                )}
              </div>
              <p className="text-xs text-slate-500 mt-0.5">
                Analyzes live SQL Server attendance, leaves, departments, and payroll snapshots queried via Dapper ORM using Groq AI.
              </p>
            </div>
          </div>

          <button
            type="button"
            disabled={aiLoading}
            onClick={() => handleGenerateAiInsights(null)}
            className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700 disabled:opacity-60 cursor-pointer self-start lg:self-auto shrink-0"
          >
            {aiLoading ? (
              <Loader2 className="w-4 h-4 animate-spin" />
            ) : (
              <Sparkles className="w-4 h-4" />
            )}
            {aiLoading ? 'Analyzing HRMS Data...' : 'Generate AI Insights'}
          </button>
        </div>

        <form
          onSubmit={(e) => {
            e.preventDefault();
            handleGenerateAiInsights(null);
          }}
          className="flex flex-col sm:flex-row gap-2.5"
        >
          <input
            type="text"
            maxLength={300}
            value={aiQuestion}
            onChange={(e) => setAiQuestion(e.target.value)}
            placeholder="Ask AI anything about today's attendance, pending leaves, departments, or payroll..."
            className="flex-1 px-3.5 py-2 text-sm border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-teal-500/30 focus:border-teal-500"
          />
          <button
            type="submit"
            disabled={aiLoading}
            className="px-4 py-2 rounded-lg border border-teal-200 bg-teal-50 text-teal-800 text-sm font-semibold hover:bg-teal-100 disabled:opacity-60 cursor-pointer shrink-0"
          >
            Ask AI
          </button>
        </form>

        <div className="flex flex-wrap items-center gap-2">
          <span className="text-xs font-medium text-slate-500">Quick prompts:</span>
          {[
            'Give an executive daily HR summary',
            'Which departments need attendance attention today?',
            'Summarize pending leaves and latest payroll status',
          ].map((prompt) => (
            <button
              key={prompt}
              type="button"
              disabled={aiLoading}
              onClick={() => handleGenerateAiInsights(prompt)}
              className="text-xs px-2.5 py-1 rounded-full bg-slate-100 text-slate-700 hover:bg-teal-50 hover:text-teal-800 border border-slate-200 cursor-pointer disabled:opacity-60"
            >
              {prompt}
            </button>
          ))}
        </div>

        {aiError && (
          <div className="p-3 rounded-xl bg-red-50 border border-red-200 text-xs text-red-800">
            {aiError}
          </div>
        )}

        {aiInsights && (
          <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 space-y-3">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div className="flex items-center gap-2">
                <span
                  className={`px-2.5 py-0.5 rounded-full text-xs font-semibold ${
                    aiInsights.overallStatus === 'Healthy'
                      ? 'bg-emerald-100 text-emerald-800'
                      : aiInsights.overallStatus === 'ActionRequired'
                        ? 'bg-red-100 text-red-800'
                        : 'bg-amber-100 text-amber-800'
                  }`}
                >
                  Status: {aiInsights.overallStatus}
                </span>
                {aiInsights.questionAsked && (
                  <span className="text-xs text-slate-500">
                    Query: &ldquo;{aiInsights.questionAsked}&rdquo;
                  </span>
                )}
              </div>
              {aiInsights.generatedAtUtc && (
                <span className="text-xs text-slate-400">
                  Generated {formatDateTime(aiInsights.generatedAtUtc)}
                </span>
              )}
            </div>

            <p className="text-sm text-slate-800 leading-relaxed">{aiInsights.summary}</p>

            <div className="grid grid-cols-1 md:grid-cols-2 gap-4 pt-1">
              <div className="bg-white border border-slate-200 rounded-xl p-3.5 space-y-2">
                <p className="text-xs font-bold uppercase tracking-wider text-slate-500">
                  Key Highlights
                </p>
                <ul className="space-y-1.5 text-xs text-slate-700 list-disc pl-4">
                  {(aiInsights.highlights || []).map((item, idx) => (
                    <li key={idx}>{item}</li>
                  ))}
                </ul>
              </div>
              <div className="bg-white border border-slate-200 rounded-xl p-3.5 space-y-2">
                <p className="text-xs font-bold uppercase tracking-wider text-teal-700">
                  Recommended Actions
                </p>
                <ul className="space-y-1.5 text-xs text-slate-700 list-disc pl-4">
                  {(aiInsights.recommendations || []).map((item, idx) => (
                    <li key={idx}>{item}</li>
                  ))}
                </ul>
              </div>
            </div>
          </div>
        )}
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className="bg-white border border-slate-200 rounded-xl p-5 shadow-xs space-y-4">
          <div className="flex items-center justify-between">
            <h3 className="text-sm font-bold text-slate-900">Employee Overview</h3>
            <Link
              to="/hrms/employees"
              className="text-xs font-semibold text-teal-700 hover:underline inline-flex items-center gap-1"
            >
              Manage <ArrowRight className="w-3.5 h-3.5" />
            </Link>
          </div>
          <div className="grid grid-cols-3 gap-3 text-center">
            <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
              <p className="text-xl font-bold text-slate-900">{emp.totalEmployees}</p>
              <p className="text-xs text-slate-500 mt-0.5">Total</p>
            </div>
            <div className="p-3 rounded-xl bg-emerald-50 border border-emerald-200">
              <p className="text-xl font-bold text-emerald-700">{emp.activeEmployees}</p>
              <p className="text-xs text-emerald-700 mt-0.5">Active</p>
            </div>
            <div className="p-3 rounded-xl bg-slate-100 border border-slate-200">
              <p className="text-xl font-bold text-slate-700">{emp.inactiveEmployees}</p>
              <p className="text-xs text-slate-600 mt-0.5">Inactive</p>
            </div>
          </div>
        </div>

        <div className="lg:col-span-2 bg-white border border-slate-200 rounded-xl p-5 shadow-xs space-y-4">
          <div className="flex items-center justify-between">
            <h3 className="text-sm font-bold text-slate-900">
              Today&apos;s Attendance Overview ({formatDate(summary?.businessDate)})
            </h3>
            <Link
              to="/hrms/attendance"
              className="text-xs font-semibold text-teal-700 hover:underline inline-flex items-center gap-1"
            >
              Open Attendance <ArrowRight className="w-3.5 h-3.5" />
            </Link>
          </div>
          <div className="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-3 text-center">
            <div className="p-3 rounded-xl bg-emerald-50 border border-emerald-200">
              <p className="text-lg font-bold text-emerald-700">{att.present}</p>
              <p className="text-xs text-emerald-700 mt-0.5">Present</p>
            </div>
            <div className="p-3 rounded-xl bg-amber-50 border border-amber-200">
              <p className="text-lg font-bold text-amber-700">{att.lateArrivals}</p>
              <p className="text-xs text-amber-700 mt-0.5">Late Arrivals</p>
            </div>
            <div className="p-3 rounded-xl bg-sky-50 border border-sky-200">
              <p className="text-lg font-bold text-sky-700">{att.halfDay}</p>
              <p className="text-xs text-sky-700 mt-0.5">Half-Day</p>
            </div>
            <div className="p-3 rounded-xl bg-blue-50 border border-blue-200">
              <p className="text-lg font-bold text-blue-700">{att.onLeave}</p>
              <p className="text-xs text-blue-700 mt-0.5">On Leave</p>
            </div>
            <div className="p-3 rounded-xl bg-red-50 border border-red-200">
              <p className="text-lg font-bold text-red-700">{att.absent}</p>
              <p className="text-xs text-red-700 mt-0.5">Absent</p>
            </div>
            <div className="p-3 rounded-xl bg-slate-100 border border-slate-200">
              <p className="text-lg font-bold text-slate-700">{att.notMarked}</p>
              <p className="text-xs text-slate-600 mt-0.5">Not Marked</p>
            </div>
          </div>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
          <div className="px-5 py-4 border-b border-slate-200 flex items-center justify-between">
            <div className="flex items-center gap-2">
              <Building2 className="w-4 h-4 text-teal-600" />
              <h3 className="text-sm font-bold text-slate-900">Department-Wise Attendance Today</h3>
            </div>
            <Link to="/hrms/attendance" className="text-xs font-semibold text-teal-700 hover:underline">
              Details
            </Link>
          </div>
          {departments.length === 0 ? (
            <EmptyState
              icon={Building2}
              title="No active employees"
              description="Add active employees to view department attendance coverage."
            />
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs sm:text-sm">
                <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                  <tr>
                    <th className="px-4 py-3 font-semibold">Department</th>
                    <th className="px-3 py-3 font-semibold text-center">Active</th>
                    <th className="px-3 py-3 font-semibold text-center">Present</th>
                    <th className="px-3 py-3 font-semibold text-center">Leave</th>
                    <th className="px-3 py-3 font-semibold text-center">Absent</th>
                    <th className="px-3 py-3 font-semibold text-center">Not Marked</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {departments.map((dept) => (
                    <tr key={dept.departmentId} className="hover:bg-slate-50/80">
                      <td className="px-4 py-3 font-medium text-slate-900">{dept.departmentName}</td>
                      <td className="px-3 py-3 text-center font-semibold text-slate-700">
                        {dept.totalEmployees}
                      </td>
                      <td className="px-3 py-3 text-center font-semibold text-emerald-700">
                        {dept.present + dept.halfDay}
                      </td>
                      <td className="px-3 py-3 text-center font-semibold text-blue-700">
                        {dept.onLeave}
                      </td>
                      <td className="px-3 py-3 text-center font-semibold text-red-700">
                        {dept.absent}
                      </td>
                      <td className="px-3 py-3 text-center font-semibold text-slate-500">
                        {dept.notMarked}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>

        <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
          <div className="px-5 py-4 border-b border-slate-200 flex items-center justify-between">
            <div className="flex items-center gap-2">
              <AlertTriangle className="w-4 h-4 text-amber-600" />
              <h3 className="text-sm font-bold text-slate-900">Attention Alerts</h3>
            </div>
            <span className="text-xs font-semibold text-slate-500">{alerts.length} active</span>
          </div>
          <div className="p-4">
            {alerts.length === 0 ? (
              <EmptyState
                icon={CheckCircle2}
                title="All clear"
                description="No pending leave approvals, missing today punches, or incomplete payroll actions."
              />
            ) : (
              <div className="space-y-3">
                {alerts.map((alert, index) => {
                  const isWarning = alert.type === 'Warning';
                  return (
                    <Link
                      key={index}
                      to={alert.navigationTarget}
                      className={`block p-3.5 rounded-xl border transition-colors ${
                        isWarning
                          ? 'bg-amber-50/70 border-amber-200 hover:bg-amber-50'
                          : 'bg-sky-50/70 border-sky-200 hover:bg-sky-50'
                      }`}
                    >
                      <div className="flex items-start justify-between gap-3">
                        <div className="flex items-start gap-2.5">
                          {isWarning ? (
                            <AlertTriangle className="w-4 h-4 text-amber-600 shrink-0 mt-0.5" />
                          ) : (
                            <Info className="w-4 h-4 text-sky-600 shrink-0 mt-0.5" />
                          )}
                          <div>
                            <p className="text-sm font-semibold text-slate-900">{alert.title}</p>
                            <p className="text-xs text-slate-600 mt-0.5">{alert.description}</p>
                          </div>
                        </div>
                        <ArrowRight className="w-4 h-4 text-slate-400 shrink-0 mt-1" />
                      </div>
                    </Link>
                  );
                })}
              </div>
            )}
          </div>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
          <div className="px-5 py-4 border-b border-slate-200 flex items-center justify-between">
            <div className="flex items-center gap-2">
              <Clock className="w-4 h-4 text-amber-600" />
              <h3 className="text-sm font-bold text-slate-900">
                Recent Pending Leave Requests ({pendingLeaves.totalPending})
              </h3>
            </div>
            <Link
              to="/hrms/leaves"
              className="text-xs font-semibold text-teal-700 hover:underline inline-flex items-center gap-1"
            >
              Review All <ArrowRight className="w-3.5 h-3.5" />
            </Link>
          </div>
          {pendingLeaves.recentRequests.length === 0 ? (
            <EmptyState
              icon={CalendarOff}
              title="No pending leave requests"
              description="All submitted employee leave requests have been reviewed."
            />
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs sm:text-sm">
                <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                  <tr>
                    <th className="px-4 py-3 font-semibold">Employee</th>
                    <th className="px-3 py-3 font-semibold">Type</th>
                    <th className="px-3 py-3 font-semibold">Duration</th>
                    <th className="px-3 py-3 font-semibold">Applied</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {pendingLeaves.recentRequests.map((req) => (
                    <tr key={req.id} className="hover:bg-slate-50/80">
                      <td className="px-4 py-3">
                        <p className="font-medium text-slate-900">{req.employeeName}</p>
                        <p className="text-xs text-slate-500">
                          <span className="font-mono text-teal-700">{req.employeeCode}</span> · {req.departmentName}
                        </p>
                      </td>
                      <td className="px-3 py-3 font-medium text-slate-700">{req.leaveType}</td>
                      <td className="px-3 py-3 text-xs text-slate-600 whitespace-nowrap">
                        {formatDate(req.fromDate)} — {formatDate(req.toDate)}
                      </td>
                      <td className="px-3 py-3 text-xs text-slate-500 whitespace-nowrap">
                        {formatDate(req.appliedDate)}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>

        <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
          <div className="px-5 py-4 border-b border-slate-200 flex items-center justify-between">
            <div className="flex items-center gap-2">
              <Wallet className="w-4 h-4 text-teal-600" />
              <h3 className="text-sm font-bold text-slate-900">Latest Payroll Summary</h3>
            </div>
            <Link
              to={payroll ? `/hrms/payroll/${payroll.id}` : '/hrms/payroll'}
              className="text-xs font-semibold text-teal-700 hover:underline inline-flex items-center gap-1"
            >
              {payroll ? 'Open Payroll Run' : 'Go to Payroll'} <ArrowRight className="w-3.5 h-3.5" />
            </Link>
          </div>
          {!payroll ? (
            <EmptyState
              icon={Wallet}
              title="No payroll generated yet"
              description="Open Payroll & Payslips to generate the first monthly payroll run."
            />
          ) : (
            <div className="p-5 space-y-4">
              <div className="flex items-center justify-between">
                <div>
                  <p className="text-base font-bold text-slate-900">{payrollPeriodTitle}</p>
                  <p className="text-xs text-slate-500">
                    Run #{payroll.id} · {payroll.totalEmployees} employee(s) · Created {formatDate(payroll.createdDate)}
                  </p>
                </div>
                <StatusBadge status={payroll.status} />
              </div>

              <div className="grid grid-cols-3 gap-3">
                <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
                  <p className="text-xs text-slate-500">Gross Payroll</p>
                  <p className="text-sm font-bold text-slate-900 mt-0.5">
                    ₹{Number(payroll.grossPayroll).toLocaleString('en-IN')}
                  </p>
                </div>
                <div className="p-3 rounded-xl bg-red-50/70 border border-red-200">
                  <p className="text-xs text-red-700">Deductions</p>
                  <p className="text-sm font-bold text-red-700 mt-0.5">
                    ₹{Number(payroll.totalDeductions).toLocaleString('en-IN')}
                  </p>
                </div>
                <div className="p-3 rounded-xl bg-teal-50 border border-teal-200">
                  <p className="text-xs text-teal-700">Net Pay</p>
                  <p className="text-sm font-bold text-teal-800 mt-0.5">
                    ₹{Number(payroll.netPay).toLocaleString('en-IN')}
                  </p>
                </div>
              </div>
            </div>
          )}
        </div>
      </div>

      <div className="bg-white border border-slate-200 rounded-xl p-5 shadow-xs space-y-4">
        <h3 className="text-sm font-bold text-slate-900">Quick Actions</h3>
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
          {quickActions.map((action) => {
            const Icon = action.icon;
            return (
              <Link
                key={action.title}
                to={action.to}
                className="p-4 rounded-xl border border-slate-200 hover:border-teal-300 hover:bg-teal-50/30 transition-colors flex items-start gap-3"
              >
                <div className={`w-9 h-9 rounded-lg ${action.color} flex items-center justify-center shrink-0`}>
                  <Icon className="w-4 h-4" />
                </div>
                <div className="min-w-0">
                  <p className="text-sm font-semibold text-slate-900">{action.title}</p>
                  <p className="text-xs text-slate-500 mt-0.5">{action.description}</p>
                </div>
              </Link>
            );
          })}
        </div>
      </div>
    </div>
  );
}
