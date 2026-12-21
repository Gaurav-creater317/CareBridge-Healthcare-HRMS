import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import {
  ArrowLeft,
  BadgeCheck,
  Banknote,
  Download,
  Eye,
  IndianRupee,
  Loader2,
  Lock,
  RefreshCw,
  Search,
  Users,
  X,
} from 'lucide-react';
import payrollService from '../../services/payrollService';
import employeeService from '../../services/employeeService';
import { getApiErrorMessage } from '../../services/api';
import { formatDateTime } from '../../utils/dateUtils';
import useDebounce from '../../hooks/useDebounce';
import useToast from '../../hooks/useToast';
import StatCard from '../../components/common/StatCard';
import StatusBadge from '../../components/common/StatusBadge';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';

const WORKFLOW_STEPS = ['Draft', 'Locked', 'Approved', 'Disbursed'];

export default function PayrollDetails() {
  const { id } = useParams();
  const { showSuccess, showError } = useToast();

  const [detail, setDetail] = useState(null);
  const [departments, setDepartments] = useState([]);
  const [searchInput, setSearchInput] = useState('');
  const debouncedSearch = useDebounce(searchInput, 300);
  const [departmentFilter, setDepartmentFilter] = useState('');

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [busyAction, setBusyAction] = useState('');

  useEffect(() => {
    employeeService
      .getDepartments()
      .then((data) => setDepartments(data || []))
      .catch(() => {});
  }, []);

  const fetchDetail = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await payrollService.getPayrollRunById(id, {
        search: debouncedSearch,
        departmentId: departmentFilter,
      });
      setDetail(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load payroll run details.'));
    } finally {
      setLoading(false);
    }
  }, [id, debouncedSearch, departmentFilter]);

  useEffect(() => {
    fetchDetail();
  }, [fetchDetail]);

  const handleAction = async (actionKey, confirmMessage, fn, successMessage) => {
    const confirmed = window.confirm(confirmMessage);
    if (!confirmed) return;

    setBusyAction(actionKey);
    try {
      await fn(id);
      showSuccess(successMessage);
      await fetchDetail();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to update payroll run.'));
    } finally {
      setBusyAction('');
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

  if (loading) {
    return <LoadingSpinner label="Loading payroll details..." />;
  }

  if (error || !detail) {
    return (
      <ErrorState
        title="Unable to load payroll run"
        message={error || 'Payroll run not found.'}
        onRetry={fetchDetail}
      />
    );
  }

  const { summary, payslips } = detail;
  const currentStepIndex = WORKFLOW_STEPS.indexOf(summary.status);
  const hasFilters = Boolean(debouncedSearch || departmentFilter);

  return (
    <div className="space-y-6">
      <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
        <div className="space-y-1">
          <Link
            to="/hrms/payroll"
            className="inline-flex items-center gap-1.5 text-xs font-semibold text-teal-700 hover:underline"
          >
            <ArrowLeft className="w-3.5 h-3.5" />
            Back to Payroll Runs
          </Link>
          <div className="flex items-center gap-3">
            <h2 className="text-xl font-bold text-slate-900">
              Payroll Run #{summary.id} · {summary.payrollMonth}
            </h2>
            <StatusBadge status={summary.status} />
          </div>
          <p className="text-xs text-slate-500">
            Last processed by {summary.processedByName || 'Admin'} · Created {formatDateTime(summary.createdAt)}
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          {summary.status === 'Draft' && (
            <>
              <button
                type="button"
                disabled={Boolean(busyAction)}
                onClick={() =>
                  handleAction(
                    'recalculate',
                    'Recalculate this Draft payroll using latest attendance, approved leaves, and salary setup?',
                    payrollService.recalculatePayroll,
                    'Draft payroll recalculated successfully.'
                  )
                }
                className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-lg border border-slate-300 bg-white text-slate-700 text-xs font-semibold hover:bg-slate-50 disabled:opacity-60 cursor-pointer"
              >
                {busyAction === 'recalculate' ? (
                  <Loader2 className="w-4 h-4 animate-spin" />
                ) : (
                  <RefreshCw className="w-4 h-4" />
                )}
                Recalculate Draft
              </button>

              <button
                type="button"
                disabled={Boolean(busyAction)}
                onClick={() =>
                  handleAction(
                    'lock',
                    `Lock payroll ${summary.payrollMonth}? Locked payroll cannot be recalculated.`,
                    payrollService.lockPayroll,
                    'Payroll locked successfully.'
                  )
                }
                className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-sky-600 text-white text-xs font-semibold hover:bg-sky-700 disabled:opacity-60 cursor-pointer"
              >
                {busyAction === 'lock' ? (
                  <Loader2 className="w-4 h-4 animate-spin" />
                ) : (
                  <Lock className="w-4 h-4" />
                )}
                Lock Payroll
              </button>
            </>
          )}

          {summary.status === 'Locked' && (
            <button
              type="button"
              disabled={Boolean(busyAction)}
              onClick={() =>
                handleAction(
                  'approve',
                  `Approve locked payroll ${summary.payrollMonth}?`,
                  payrollService.approvePayroll,
                  'Payroll approved successfully.'
                )
              }
              className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-emerald-600 text-white text-xs font-semibold hover:bg-emerald-700 disabled:opacity-60 cursor-pointer"
            >
              {busyAction === 'approve' ? (
                <Loader2 className="w-4 h-4 animate-spin" />
              ) : (
                <BadgeCheck className="w-4 h-4" />
              )}
              Approve Payroll
            </button>
          )}

          {summary.status === 'Approved' && (
            <button
              type="button"
              disabled={Boolean(busyAction)}
              onClick={() =>
                handleAction(
                  'disburse',
                  `Mark approved payroll ${summary.payrollMonth} as Disbursed?`,
                  payrollService.disbursePayroll,
                  'Payroll marked as disbursed.'
                )
              }
              className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-teal-600 text-white text-xs font-semibold hover:bg-teal-700 disabled:opacity-60 cursor-pointer"
            >
              {busyAction === 'disburse' ? (
                <Loader2 className="w-4 h-4 animate-spin" />
              ) : (
                <Banknote className="w-4 h-4" />
              )}
              Mark as Disbursed
            </button>
          )}
        </div>
      </div>

      <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs grid grid-cols-2 sm:grid-cols-4 gap-3">
        {WORKFLOW_STEPS.map((step, index) => {
          const isCompleted = index < currentStepIndex;
          const isCurrent = index === currentStepIndex;
          return (
            <div
              key={step}
              className={`p-3 rounded-lg border text-xs font-semibold ${
                isCurrent
                  ? 'border-teal-500 bg-teal-50 text-teal-800'
                  : isCompleted
                  ? 'border-emerald-200 bg-emerald-50 text-emerald-700'
                  : 'border-slate-200 bg-slate-50 text-slate-400'
              }`}
            >
              {index + 1}. {step}
              {step === 'Locked' && summary.lockedAt && (
                <span className="block font-normal mt-0.5">{formatDateTime(summary.lockedAt)}</span>
              )}
              {step === 'Approved' && summary.approvedAt && (
                <span className="block font-normal mt-0.5">{formatDateTime(summary.approvedAt)}</span>
              )}
              {step === 'Disbursed' && summary.disbursedAt && (
                <span className="block font-normal mt-0.5">{formatDateTime(summary.disbursedAt)}</span>
              )}
            </div>
          );
        })}
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <StatCard
          title="Gross Earnings"
          value={`₹${Number(summary.totalGrossEarnings).toLocaleString('en-IN')}`}
          subtitle={`${summary.totalEmployees} employee payslip(s)`}
          icon={IndianRupee}
          accent="blue"
        />
        <StatCard
          title="Total Deductions"
          value={`₹${Number(summary.totalDeductions).toLocaleString('en-IN')}`}
          subtitle="PF, ESI, PT, TDS & custom"
          icon={Users}
          accent="amber"
        />
        <StatCard
          title="Net Payable"
          value={`₹${Number(summary.totalNetPay).toLocaleString('en-IN')}`}
          subtitle="Final payout snapshot"
          icon={Banknote}
          accent="emerald"
        />
        <StatCard
          title="Loss of Pay (LOP)"
          value={`₹${Number(summary.totalLopAmount).toLocaleString('en-IN')}`}
          subtitle="Unpaid absence deductions"
          icon={Lock}
          accent="sky"
        />
      </div>

      <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs flex flex-col md:flex-row items-stretch md:items-center gap-3">
        <div className="flex-1 relative">
          <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={searchInput}
            onChange={(e) => setSearchInput(e.target.value)}
            placeholder="Search Employee Code or name..."
            className="w-full pl-9 pr-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
          />
        </div>

        <select
          value={departmentFilter}
          onChange={(e) => setDepartmentFilter(e.target.value)}
          className="px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
        >
          <option value="">All Departments</option>
          {departments.map((dept) => (
            <option key={dept.id} value={dept.id}>
              {dept.name}
            </option>
          ))}
        </select>

        {hasFilters && (
          <button
            type="button"
            onClick={() => {
              setSearchInput('');
              setDepartmentFilter('');
            }}
            className="inline-flex items-center gap-1 px-3 py-2 rounded-lg border border-slate-300 text-xs font-medium text-slate-600 hover:bg-slate-50 cursor-pointer"
          >
            <X className="w-3.5 h-3.5" />
            Clear
          </button>
        )}
      </div>

      {payslips.length === 0 ? (
        <EmptyState
          icon={Users}
          title="No matching payslips"
          description="Try clearing your search or department filter."
        />
      ) : (
        <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-4 py-3.5 font-semibold">Employee</th>
                  <th className="px-4 py-3.5 font-semibold">Paid / LOP</th>
                  <th className="px-4 py-3.5 font-semibold">OT Hrs</th>
                  <th className="px-4 py-3.5 font-semibold">Earnings</th>
                  <th className="px-4 py-3.5 font-semibold">PF</th>
                  <th className="px-4 py-3.5 font-semibold">ESI</th>
                  <th className="px-4 py-3.5 font-semibold">PT</th>
                  <th className="px-4 py-3.5 font-semibold">TDS</th>
                  <th className="px-4 py-3.5 font-semibold">Net Pay</th>
                  <th className="px-4 py-3.5 font-semibold">Flag</th>
                  <th className="px-4 py-3.5 font-semibold text-right">Payslip</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {payslips.map((slip) => (
                  <tr key={slip.id} className="hover:bg-slate-50/80 transition-colors">
                    <td className="px-4 py-3.5">
                      <p className="font-semibold text-slate-900">{slip.employeeName}</p>
                      <p className="text-xs text-slate-500">
                        <span className="font-mono text-teal-700">{slip.employeeCode}</span> · {slip.departmentName}
                      </p>
                    </td>
                    <td className="px-4 py-3.5 text-xs text-slate-700">
                      {Number(slip.paidDays).toFixed(1)}/{slip.totalDays}
                      <span className="block text-slate-500">LOP {Number(slip.lopDays).toFixed(1)}</span>
                    </td>
                    <td className="px-4 py-3.5 text-xs text-slate-700">
                      {Number(slip.overtimeHours).toFixed(1)} h
                    </td>
                    <td className="px-4 py-3.5 text-slate-800">
                      ₹{Number(slip.grossEarnings).toLocaleString('en-IN')}
                    </td>
                    <td className="px-4 py-3.5 text-xs text-slate-600">
                      ₹{Number(slip.pfAmount).toLocaleString('en-IN')}
                    </td>
                    <td className="px-4 py-3.5 text-xs text-slate-600">
                      ₹{Number(slip.esiAmount).toLocaleString('en-IN')}
                    </td>
                    <td className="px-4 py-3.5 text-xs text-slate-600">
                      ₹{Number(slip.professionalTaxAmount).toLocaleString('en-IN')}
                    </td>
                    <td className="px-4 py-3.5 text-xs text-slate-600">
                      ₹{Number(slip.tdsAmount).toLocaleString('en-IN')}
                    </td>
                    <td className="px-4 py-3.5 font-bold text-teal-700">
                      ₹{Number(slip.netPay).toLocaleString('en-IN')}
                    </td>
                    <td className="px-4 py-3.5">
                      {slip.attentionFlag ? (
                        <span className="px-2 py-0.5 rounded-full bg-amber-50 text-amber-800 border border-amber-200 text-xs font-semibold">
                          {slip.attentionFlag}
                        </span>
                      ) : (
                        <span className="text-slate-400 text-xs">—</span>
                      )}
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
  );
}
