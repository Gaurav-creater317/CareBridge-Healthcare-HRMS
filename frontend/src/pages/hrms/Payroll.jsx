import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import {
  BadgeCheck,
  Banknote,
  CheckCircle2,
  Clock,
  Download,
  Eye,
  FileText,
  IndianRupee,
  Loader2,
  Lock,
  Play,
  Search,
  Wallet,
  X,
} from 'lucide-react';
import payrollService from '../../services/payrollService';
import employeeService from '../../services/employeeService';
import { getApiErrorMessage } from '../../services/api';
import { formatDate } from '../../utils/dateUtils';
import useDebounce from '../../hooks/useDebounce';
import useToast from '../../hooks/useToast';
import StatCard from '../../components/common/StatCard';
import StatusBadge from '../../components/common/StatusBadge';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';

const MONTHS = [
  { value: 1, label: 'January' },
  { value: 2, label: 'February' },
  { value: 3, label: 'March' },
  { value: 4, label: 'April' },
  { value: 5, label: 'May' },
  { value: 6, label: 'June' },
  { value: 7, label: 'July' },
  { value: 8, label: 'August' },
  { value: 9, label: 'September' },
  { value: 10, label: 'October' },
  { value: 11, label: 'November' },
  { value: 12, label: 'December' },
];

const PAYROLL_STATUSES = ['Draft', 'Locked', 'Approved', 'Disbursed'];

function formatMonthLabel(year, month) {
  const found = MONTHS.find((m) => m.value === Number(month));
  return `${found?.label || month} ${year}`;
}

export default function Payroll() {
  const { showSuccess, showError } = useToast();
  const navigate = useNavigate();

  const [activeTab, setActiveTab] = useState('runs');

  const now = new Date();
  const currentYear = now.getFullYear();
  const [generateYear, setGenerateYear] = useState(currentYear);
  const [generateMonth, setGenerateMonth] = useState(now.getMonth() + 1);
  const [generating, setGenerating] = useState(false);

  const [statusFilter, setStatusFilter] = useState('');
  const [runs, setRuns] = useState([]);
  const [loadingRuns, setLoadingRuns] = useState(true);
  const [runsError, setRunsError] = useState('');
  const [actionBusyId, setActionBusyId] = useState(null);

  const [departments, setDepartments] = useState([]);
  const [slipSearch, setSlipSearch] = useState('');
  const debouncedSlipSearch = useDebounce(slipSearch, 300);
  const [slipDeptFilter, setSlipDeptFilter] = useState('');
  const [slipYearFilter, setSlipYearFilter] = useState('');
  const [slipMonthFilter, setSlipMonthFilter] = useState('');
  const [payslips, setPayslips] = useState([]);
  const [loadingSlips, setLoadingSlips] = useState(false);
  const [slipsError, setSlipsError] = useState('');

  useEffect(() => {
    employeeService
      .getDepartments()
      .then((data) => setDepartments(data || []))
      .catch(() => {});
  }, []);

  const fetchRuns = useCallback(async () => {
    setLoadingRuns(true);
    setRunsError('');
    try {
      const data = await payrollService.getPayrollRuns({ status: statusFilter });
      setRuns(data || []);
    } catch (err) {
      setRunsError(getApiErrorMessage(err, 'Failed to load payroll runs.'));
    } finally {
      setLoadingRuns(false);
    }
  }, [statusFilter]);

  useEffect(() => {
    if (activeTab === 'runs') {
      fetchRuns();
    }
  }, [activeTab, fetchRuns]);

  const fetchPayslips = useCallback(async () => {
    setLoadingSlips(true);
    setSlipsError('');
    try {
      const data = await payrollService.searchPayslips({
        search: debouncedSlipSearch,
        departmentId: slipDeptFilter,
        year: slipYearFilter,
        month: slipMonthFilter,
      });
      setPayslips(data || []);
    } catch (err) {
      setSlipsError(getApiErrorMessage(err, 'Failed to load payslips.'));
    } finally {
      setLoadingSlips(false);
    }
  }, [debouncedSlipSearch, slipDeptFilter, slipYearFilter, slipMonthFilter]);

  useEffect(() => {
    if (activeTab === 'payslips') {
      fetchPayslips();
    }
  }, [activeTab, fetchPayslips]);

  const handleGeneratePayroll = async () => {
    const label = formatMonthLabel(generateYear, generateMonth);
    const confirmed = window.confirm(
      `Generate monthly payroll for ${label}? This will calculate salaries for all eligible active employees using current Attendance and Salary Setup rules.`
    );
    if (!confirmed) return;

    setGenerating(true);
    try {
      const detail = await payrollService.generatePayroll({
        year: Number(generateYear),
        month: Number(generateMonth),
      });
      showSuccess(`Draft payroll generated for ${label} (${detail.summary.totalEmployees} employee(s)).`);
      navigate(`/hrms/payroll/${detail.summary.id}`);
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to generate payroll.'));
    } finally {
      setGenerating(false);
    }
  };

  const handleRunAction = async (run, action) => {
    const labels = {
      lock: { verb: 'Lock', fn: payrollService.lockPayroll, msg: 'Payroll locked.' },
      approve: { verb: 'Approve', fn: payrollService.approvePayroll, msg: 'Payroll approved.' },
      disburse: { verb: 'Mark as Disbursed', fn: payrollService.disbursePayroll, msg: 'Payroll marked as disbursed.' },
    };
    const cfg = labels[action];
    if (!cfg) return;

    const confirmed = window.confirm(
      `${cfg.verb} payroll for ${formatMonthLabel(run.year, run.month)}?`
    );
    if (!confirmed) return;

    setActionBusyId(run.id);
    try {
      await cfg.fn(run.id);
      showSuccess(cfg.msg);
      await fetchRuns();
    } catch (err) {
      showError(getApiErrorMessage(err, `Failed to ${cfg.verb.toLowerCase()} payroll.`));
    } finally {
      setActionBusyId(null);
    }
  };

  const handleDownloadPdf = async (slip) => {
    try {
      await payrollService.downloadPayslipPdf(
        slip.id,
        `Payslip-${slip.employeeCode}-${slip.payrollMonth}.pdf`
      );
      showSuccess('Payslip PDF downloaded.');
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to download payslip PDF.'));
    }
  };

  const yearOptions = [currentYear - 2, currentYear - 1, currentYear, currentYear + 1];
  const draftCount = runs.filter((r) => r.status === 'Draft').length;
  const disbursedCount = runs.filter((r) => r.status === 'Disbursed').length;
  const latestNet = runs[0]?.totalNetPay ?? 0;

  const hasSlipFilters = Boolean(
    debouncedSlipSearch || slipDeptFilter || slipYearFilter || slipMonthFilter
  );

  return (
    <div className="space-y-6">
      <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-teal-50 text-teal-600 flex items-center justify-center">
            <Wallet className="w-5 h-5" />
          </div>
          <div>
            <h2 className="text-lg font-bold text-slate-900">Payroll &amp; Payslips</h2>
            <p className="text-sm text-slate-500">
              Generate monthly payroll runs, track Draft to Disbursed approvals, and download employee PDF payslips.
            </p>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2 bg-white border border-slate-200 rounded-xl p-2 shadow-xs">
          <select
            value={generateMonth}
            onChange={(e) => setGenerateMonth(Number(e.target.value))}
            aria-label="Payroll month"
            className="px-3 py-1.5 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
          >
            {MONTHS.map((m) => (
              <option key={m.value} value={m.value}>
                {m.label}
              </option>
            ))}
          </select>

          <select
            value={generateYear}
            onChange={(e) => setGenerateYear(Number(e.target.value))}
            aria-label="Payroll year"
            className="px-3 py-1.5 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
          >
            {yearOptions.map((y) => (
              <option key={y} value={y}>
                {y}
              </option>
            ))}
          </select>

          <button
            type="button"
            disabled={generating}
            onClick={handleGeneratePayroll}
            className="inline-flex items-center gap-1.5 px-4 py-1.5 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700 disabled:opacity-60 cursor-pointer"
          >
            {generating ? (
              <Loader2 className="w-4 h-4 animate-spin" />
            ) : (
              <Play className="w-4 h-4" />
            )}
            Generate Payroll
          </button>
        </div>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <StatCard
          title="Payroll Runs"
          value={runs.length}
          subtitle="Total periods generated"
          icon={FileText}
          accent="blue"
        />
        <StatCard
          title="Draft Runs"
          value={draftCount}
          subtitle="Open for recalculation"
          icon={Clock}
          accent="amber"
        />
        <StatCard
          title="Disbursed"
          value={disbursedCount}
          subtitle="Completed cycles"
          icon={CheckCircle2}
          accent="emerald"
        />
        <StatCard
          title="Latest Net Payroll"
          value={`₹${Number(latestNet).toLocaleString('en-IN')}`}
          subtitle={runs[0] ? formatMonthLabel(runs[0].year, runs[0].month) : 'No runs yet'}
          icon={IndianRupee}
          accent="sky"
        />
      </div>

      <div className="flex items-center gap-2 border-b border-slate-200">
        <button
          type="button"
          onClick={() => setActiveTab('runs')}
          className={`px-4 py-2.5 text-sm font-semibold border-b-2 transition-colors cursor-pointer ${
            activeTab === 'runs'
              ? 'border-teal-600 text-teal-700'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          Payroll Runs
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('payslips')}
          className={`px-4 py-2.5 text-sm font-semibold border-b-2 transition-colors cursor-pointer ${
            activeTab === 'payslips'
              ? 'border-teal-600 text-teal-700'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          Payslips Directory
        </button>
      </div>

      {activeTab === 'runs' ? (
        <div className="space-y-4">
          <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs flex flex-wrap items-center justify-between gap-3">
            <p className="text-xs text-slate-500">
              Workflow: <span className="font-semibold text-slate-700">Draft → Locked → Approved → Disbursed</span>
            </p>
            <div className="flex items-center gap-2">
              <select
                value={statusFilter}
                onChange={(e) => setStatusFilter(e.target.value)}
                className="px-3 py-1.5 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
              >
                <option value="">All Statuses</option>
                {PAYROLL_STATUSES.map((st) => (
                  <option key={st} value={st}>
                    {st}
                  </option>
                ))}
              </select>
              {statusFilter && (
                <button
                  type="button"
                  onClick={() => setStatusFilter('')}
                  className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg border border-slate-300 text-xs font-medium text-slate-600 hover:bg-slate-50 cursor-pointer"
                >
                  <X className="w-3.5 h-3.5" />
                  Clear
                </button>
              )}
            </div>
          </div>

          {loadingRuns ? (
            <LoadingSpinner label="Loading payroll runs..." />
          ) : runsError ? (
            <ErrorState title="Unable to load payroll runs" message={runsError} onRetry={fetchRuns} />
          ) : runs.length === 0 ? (
            <EmptyState
              icon={Wallet}
              title="No payroll runs found"
              description="Select a Month and Year above, then click Generate Payroll to compute employee payslips."
            />
          ) : (
            <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                    <tr>
                      <th className="px-4 py-3.5 font-semibold">Period</th>
                      <th className="px-4 py-3.5 font-semibold">Employees</th>
                      <th className="px-4 py-3.5 font-semibold">Gross Payroll</th>
                      <th className="px-4 py-3.5 font-semibold">Deductions</th>
                      <th className="px-4 py-3.5 font-semibold">Net Payroll</th>
                      <th className="px-4 py-3.5 font-semibold">Status</th>
                      <th className="px-4 py-3.5 font-semibold">Created</th>
                      <th className="px-4 py-3.5 font-semibold text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {runs.map((run) => (
                      <tr key={run.id} className="hover:bg-slate-50/80 transition-colors">
                        <td className="px-4 py-3.5 font-semibold text-slate-900">
                          {formatMonthLabel(run.year, run.month)}
                          <span className="block font-mono text-xs font-normal text-slate-500">
                            {run.payrollMonth}
                          </span>
                        </td>
                        <td className="px-4 py-3.5 font-medium text-slate-700">{run.totalEmployees}</td>
                        <td className="px-4 py-3.5 text-slate-800">
                          ₹{Number(run.totalGrossEarnings).toLocaleString('en-IN')}
                        </td>
                        <td className="px-4 py-3.5 text-red-700">
                          ₹{Number(run.totalDeductions).toLocaleString('en-IN')}
                        </td>
                        <td className="px-4 py-3.5 font-bold text-teal-700">
                          ₹{Number(run.totalNetPay).toLocaleString('en-IN')}
                        </td>
                        <td className="px-4 py-3.5">
                          <StatusBadge status={run.status} />
                        </td>
                        <td className="px-4 py-3.5 text-xs text-slate-500">
                          {formatDate(run.createdAt)}
                        </td>
                        <td className="px-4 py-3.5 text-right whitespace-nowrap">
                          <div className="inline-flex items-center gap-1">
                            <Link
                              to={`/hrms/payroll/${run.id}`}
                              className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-slate-700 hover:bg-slate-100"
                            >
                              <Eye className="w-3.5 h-3.5" />
                              Details
                            </Link>

                            {run.status === 'Draft' && (
                              <button
                                type="button"
                                disabled={actionBusyId === run.id}
                                onClick={() => handleRunAction(run, 'lock')}
                                className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-sky-700 hover:bg-sky-50 cursor-pointer"
                              >
                                <Lock className="w-3.5 h-3.5" />
                                Lock
                              </button>
                            )}

                            {run.status === 'Locked' && (
                              <button
                                type="button"
                                disabled={actionBusyId === run.id}
                                onClick={() => handleRunAction(run, 'approve')}
                                className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-emerald-700 hover:bg-emerald-50 cursor-pointer"
                              >
                                <BadgeCheck className="w-3.5 h-3.5" />
                                Approve
                              </button>
                            )}

                            {run.status === 'Approved' && (
                              <button
                                type="button"
                                disabled={actionBusyId === run.id}
                                onClick={() => handleRunAction(run, 'disburse')}
                                className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-teal-700 hover:bg-teal-50 cursor-pointer"
                              >
                                <Banknote className="w-3.5 h-3.5" />
                                Disburse
                              </button>
                            )}
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>
      ) : (
        <div className="space-y-4">
          <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs grid grid-cols-1 md:grid-cols-4 gap-3">
            <div className="relative">
              <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={slipSearch}
                onChange={(e) => setSlipSearch(e.target.value)}
                placeholder="Search Employee Code or name..."
                className="w-full pl-9 pr-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
              />
            </div>

            <select
              value={slipDeptFilter}
              onChange={(e) => setSlipDeptFilter(e.target.value)}
              className="px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
            >
              <option value="">All Departments</option>
              {departments.map((dept) => (
                <option key={dept.id} value={dept.id}>
                  {dept.name}
                </option>
              ))}
            </select>

            <select
              value={slipMonthFilter}
              onChange={(e) => setSlipMonthFilter(e.target.value)}
              className="px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
            >
              <option value="">All Months</option>
              {MONTHS.map((m) => (
                <option key={m.value} value={m.value}>
                  {m.label}
                </option>
              ))}
            </select>

            <div className="flex items-center gap-2">
              <select
                value={slipYearFilter}
                onChange={(e) => setSlipYearFilter(e.target.value)}
                className="flex-1 px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
              >
                <option value="">All Years</option>
                {yearOptions.map((y) => (
                  <option key={y} value={y}>
                    {y}
                  </option>
                ))}
              </select>

              {hasSlipFilters && (
                <button
                  type="button"
                  onClick={() => {
                    setSlipSearch('');
                    setSlipDeptFilter('');
                    setSlipMonthFilter('');
                    setSlipYearFilter('');
                  }}
                  className="inline-flex items-center gap-1 px-3 py-2 rounded-lg border border-slate-300 text-xs font-medium text-slate-600 hover:bg-slate-50 cursor-pointer"
                >
                  <X className="w-3.5 h-3.5" />
                  Clear
                </button>
              )}
            </div>
          </div>

          {loadingSlips ? (
            <LoadingSpinner label="Loading payslips..." />
          ) : slipsError ? (
            <ErrorState title="Unable to load payslips" message={slipsError} onRetry={fetchPayslips} />
          ) : payslips.length === 0 ? (
            <EmptyState
              icon={FileText}
              title={hasSlipFilters ? 'No matching payslips' : 'No payslips generated yet'}
              description="Generate a monthly payroll run first to inspect and download individual employee payslips."
            />
          ) : (
            <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                    <tr>
                      <th className="px-4 py-3.5 font-semibold">Period</th>
                      <th className="px-4 py-3.5 font-semibold">Code</th>
                      <th className="px-4 py-3.5 font-semibold">Employee</th>
                      <th className="px-4 py-3.5 font-semibold">Department</th>
                      <th className="px-4 py-3.5 font-semibold">Paid / LOP</th>
                      <th className="px-4 py-3.5 font-semibold">Gross</th>
                      <th className="px-4 py-3.5 font-semibold">Deductions</th>
                      <th className="px-4 py-3.5 font-semibold">Net Pay</th>
                      <th className="px-4 py-3.5 font-semibold">Status</th>
                      <th className="px-4 py-3.5 font-semibold text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {payslips.map((slip) => (
                      <tr key={slip.id} className="hover:bg-slate-50/80 transition-colors">
                        <td className="px-4 py-3.5 font-mono text-xs text-slate-700">
                          {slip.payrollMonth}
                        </td>
                        <td className="px-4 py-3.5 font-mono text-xs font-semibold text-teal-700">
                          {slip.employeeCode}
                        </td>
                        <td className="px-4 py-3.5 font-medium text-slate-900">{slip.employeeName}</td>
                        <td className="px-4 py-3.5 text-slate-600">{slip.departmentName}</td>
                        <td className="px-4 py-3.5 text-xs text-slate-600">
                          {Number(slip.paidDays).toFixed(1)}/{slip.totalDays} d (LOP {Number(slip.lopDays).toFixed(1)})
                        </td>
                        <td className="px-4 py-3.5 text-slate-800">
                          ₹{Number(slip.grossEarnings).toLocaleString('en-IN')}
                        </td>
                        <td className="px-4 py-3.5 text-red-700">
                          ₹{Number(slip.totalDeductions).toLocaleString('en-IN')}
                        </td>
                        <td className="px-4 py-3.5 font-bold text-teal-700">
                          ₹{Number(slip.netPay).toLocaleString('en-IN')}
                        </td>
                        <td className="px-4 py-3.5">
                          <StatusBadge status={slip.payrollStatus} />
                        </td>
                        <td className="px-4 py-3.5 text-right whitespace-nowrap">
                          <div className="inline-flex items-center gap-1">
                            <Link
                              to={`/hrms/payslips/${slip.id}`}
                              className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-slate-700 hover:bg-slate-100"
                            >
                              <Eye className="w-3.5 h-3.5" />
                              View
                            </Link>
                            <button
                              type="button"
                              onClick={() => handleDownloadPdf(slip)}
                              className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-teal-700 hover:bg-teal-50 cursor-pointer"
                            >
                              <Download className="w-3.5 h-3.5" />
                              PDF
                            </button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>
      )}
    </div>
  );
}
