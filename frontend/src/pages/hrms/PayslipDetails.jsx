import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { ArrowLeft, Download, HeartPulse, Printer } from 'lucide-react';
import payrollService from '../../services/payrollService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';
import StatusBadge from '../../components/common/StatusBadge';
import LoadingSpinner from '../../components/common/LoadingSpinner';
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

function MoneyRow({ label, amount }) {
  return (
    <tr className="border-b border-slate-100 last:border-b-0">
      <td className="py-2 text-sm text-slate-700">{label}</td>
      <td className="py-2 text-sm font-medium text-slate-900 text-right font-mono">
        ₹{Number(amount).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
      </td>
    </tr>
  );
}

export default function PayslipDetails() {
  const { id } = useParams();
  const { showSuccess, showError } = useToast();

  const [payslip, setPayslip] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [downloading, setDownloading] = useState(false);

  const fetchPayslip = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await payrollService.getPayslipById(id);
      setPayslip(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load payslip details.'));
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    fetchPayslip();
  }, [fetchPayslip]);

  const handleDownloadPdf = async () => {
    if (!payslip) return;
    setDownloading(true);
    try {
      await payrollService.downloadPayslipPdf(
        payslip.id,
        `Payslip-${payslip.employeeCode}-${payslip.payrollMonth}.pdf`
      );
      showSuccess('Payslip PDF downloaded.');
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to download payslip PDF.'));
    } finally {
      setDownloading(false);
    }
  };

  if (loading) {
    return <LoadingSpinner label="Loading payslip..." />;
  }

  if (error || !payslip) {
    return (
      <ErrorState
        title="Unable to load payslip"
        message={error || 'Payslip not found.'}
        onRetry={fetchPayslip}
      />
    );
  }

  const periodTitle = `${MONTH_NAMES[payslip.month - 1] || payslip.month} ${payslip.year}`;

  return (
    <div className="space-y-5 max-w-4xl mx-auto">
      <div className="flex flex-wrap items-center justify-between gap-3 print:hidden">
        <div className="flex items-center gap-4">
          <Link
            to={`/hrms/payroll/${payslip.payrollRunId}`}
            className="inline-flex items-center gap-1.5 text-xs font-semibold text-teal-700 hover:underline"
          >
            <ArrowLeft className="w-3.5 h-3.5" />
            Back to Payroll Run #{payslip.payrollRunId}
          </Link>
        </div>

        <div className="flex items-center gap-2">
          <button
            type="button"
            onClick={() => window.print()}
            className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-lg border border-slate-300 bg-white text-slate-700 text-xs font-semibold hover:bg-slate-50 cursor-pointer"
          >
            <Printer className="w-4 h-4" />
            Print Payslip
          </button>
          <button
            type="button"
            disabled={downloading}
            onClick={handleDownloadPdf}
            className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-teal-600 text-white text-xs font-semibold hover:bg-teal-700 disabled:opacity-60 cursor-pointer"
          >
            <Download className="w-4 h-4" />
            {downloading ? 'Downloading...' : 'Download PDF'}
          </button>
        </div>
      </div>

      <div className="bg-white border border-slate-200 rounded-2xl shadow-xs overflow-hidden print:shadow-none">
        <div className="px-6 py-5 bg-teal-700 text-white flex flex-col sm:flex-row sm:items-center justify-between gap-3">
          <div className="flex items-center gap-3">
            <div className="w-10 h-10 rounded-xl bg-white/15 flex items-center justify-center">
              <HeartPulse className="w-6 h-6" />
            </div>
            <div>
              <h2 className="text-lg font-bold">CareBridge Healthcare</h2>
              <p className="text-xs text-teal-100">
                Employee Salary Payslip · {periodTitle} (#{payslip.id})
              </p>
            </div>
          </div>
          <StatusBadge status={payslip.payrollStatus} />
        </div>

        <div className="p-6 space-y-6">
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4 p-4 rounded-xl bg-slate-50 border border-slate-200 text-sm">
            <div>
              <p className="text-xs text-slate-500">Employee Name</p>
              <p className="font-semibold text-slate-900">{payslip.employeeName}</p>
            </div>
            <div>
              <p className="text-xs text-slate-500">Employee Code</p>
              <p className="font-mono font-semibold text-teal-700">{payslip.employeeCode}</p>
            </div>
            <div>
              <p className="text-xs text-slate-500">Department &amp; Designation</p>
              <p className="font-medium text-slate-800">
                {payslip.departmentName} · {payslip.designation}
              </p>
            </div>
            <div>
              <p className="text-xs text-slate-500">Pay Period</p>
              <p className="font-medium text-slate-800">{periodTitle}</p>
            </div>
            <div>
              <p className="text-xs text-slate-500">Working / Paid / LOP Days</p>
              <p className="font-medium text-slate-800">
                {payslip.totalDays} total · {Number(payslip.paidDays).toFixed(1)} paid ·{' '}
                {Number(payslip.lopDays).toFixed(1)} LOP
              </p>
            </div>
            <div>
              <p className="text-xs text-slate-500">Attendance Breakdown</p>
              <p className="text-xs text-slate-700 mt-0.5">
                Present {payslip.presentDays} · Half-Day {payslip.halfDays} · PaidLeave {payslip.paidLeaveDays} · Absent {payslip.absentDays} · OT {Number(payslip.overtimeHours).toFixed(1)}h
              </p>
            </div>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
            <div className="border border-slate-200 rounded-xl p-4">
              <h3 className="text-xs font-bold uppercase tracking-wider text-teal-700 pb-2 border-b border-slate-200">
                Earnings
              </h3>
              <table className="w-full mt-2">
                <tbody>
                  <MoneyRow label="Basic Salary" amount={payslip.basicAmount} />
                  <MoneyRow label="House Rent Allowance (HRA)" amount={payslip.hraAmount} />
                  <MoneyRow label="Special Allowance" amount={payslip.specialAllowanceAmount} />
                  <MoneyRow
                    label={`Overtime (${Number(payslip.overtimeHours).toFixed(1)} hrs)`}
                    amount={payslip.overtimeAmount}
                  />
                  <MoneyRow
                    label={`Night Shift Allowance (${payslip.nightShifts} shift(s))`}
                    amount={payslip.nightAllowanceAmount}
                  />
                  {payslip.customEarnings.map((item, idx) => (
                    <MoneyRow key={idx} label={item.Name || item.name} amount={item.Amount ?? item.amount} />
                  ))}
                </tbody>
                <tfoot>
                  <tr className="border-t-2 border-slate-200">
                    <td className="pt-3 text-sm font-bold text-slate-900">Gross Earnings</td>
                    <td className="pt-3 text-sm font-bold text-teal-700 text-right font-mono">
                      ₹{Number(payslip.grossEarnings).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </td>
                  </tr>
                </tfoot>
              </table>
            </div>

            <div className="border border-slate-200 rounded-xl p-4">
              <h3 className="text-xs font-bold uppercase tracking-wider text-red-700 pb-2 border-b border-slate-200">
                Deductions
              </h3>
              <table className="w-full mt-2">
                <tbody>
                  <MoneyRow label="Provident Fund (PF)" amount={payslip.pfAmount} />
                  <MoneyRow label="Employee State Insurance (ESI)" amount={payslip.esiAmount} />
                  <MoneyRow label="Professional Tax (PT)" amount={payslip.professionalTaxAmount} />
                  <MoneyRow label="Income Tax (TDS)" amount={payslip.tdsAmount} />
                  {payslip.customDeductions.map((item, idx) => (
                    <MoneyRow key={idx} label={item.Name || item.name} amount={item.Amount ?? item.amount} />
                  ))}
                </tbody>
                <tfoot>
                  <tr className="border-t-2 border-slate-200">
                    <td className="pt-3 text-sm font-bold text-slate-900">Total Deductions</td>
                    <td className="pt-3 text-sm font-bold text-red-700 text-right font-mono">
                      ₹{Number(payslip.totalDeductions).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                    </td>
                  </tr>
                </tfoot>
              </table>
              {payslip.lopAmount > 0 && (
                <p className="text-xs text-slate-500 mt-3 pt-2 border-t border-slate-100">
                  Loss of Pay adjustment already excluded from pro-rated earnings: ₹
                  {Number(payslip.lopAmount).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
                </p>
              )}
            </div>
          </div>

          <div className="p-5 rounded-xl bg-teal-50 border border-teal-200 flex flex-col sm:flex-row sm:items-center justify-between gap-2">
            <div>
              <p className="text-xs font-semibold uppercase tracking-wider text-teal-700">
                Final Net Payable Salary
              </p>
              <p className="text-xs text-slate-600">
                Gross Earnings minus Total Deductions (historical calculation snapshot)
              </p>
            </div>
            <p className="text-2xl font-bold text-teal-800 font-mono">
              ₹{Number(payslip.netPay).toLocaleString('en-IN', { minimumFractionDigits: 2 })}
            </p>
          </div>
        </div>
      </div>
    </div>
  );
}
