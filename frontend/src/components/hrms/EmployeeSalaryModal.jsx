import { useState } from 'react';
import { IndianRupee, Loader2, X } from 'lucide-react';

export default function EmployeeSalaryModal({
  employee,
  config,
  onClose,
  onSubmit,
  isSubmitting = false,
  backendError = '',
}) {
  const [grossSalary, setGrossSalary] = useState(
    employee?.monthlyGrossSalary ? String(employee.monthlyGrossSalary) : ''
  );
  const [clientError, setClientError] = useState('');

  if (!employee) return null;

  const grossValue = Number(grossSalary) || 0;
  const basicPct = Number(config?.basicPercent ?? 50);
  const hraPct = Number(config?.hraPercent ?? 20);
  const previewBasic = ((grossValue * basicPct) / 100).toFixed(2);
  const previewHra = ((grossValue * hraPct) / 100).toFixed(2);
  const previewSpecial = (grossValue - Number(previewBasic) - Number(previewHra)).toFixed(2);
  const activeError = clientError || backendError;

  const handleSubmit = (e) => {
    e.preventDefault();
    setClientError('');

    const parsed = Number(grossSalary);
    if (!Number.isFinite(parsed) || parsed <= 0 || parsed > 10000000) {
      setClientError('Monthly gross salary must be between 0.01 and 10,000,000.');
      return;
    }

    const confirmed = window.confirm(
      `Update Monthly Gross Salary for ${employee.employeeName} (${employee.employeeCode}) to ₹${parsed.toLocaleString('en-IN')}?`
    );
    if (!confirmed) return;

    onSubmit(employee.employeeId, parsed);
  };

  return (
    <div className="fixed inset-0 z-50 bg-slate-900/50 flex items-center justify-center p-4">
      <div className="bg-white rounded-2xl border border-slate-200 max-w-md w-full shadow-xl overflow-hidden">
        <div className="px-6 py-4 border-b border-slate-200 flex items-center justify-between">
          <div className="flex items-center gap-2.5">
            <div className="w-8 h-8 rounded-lg bg-teal-50 text-teal-600 flex items-center justify-center">
              <IndianRupee className="w-4 h-4" />
            </div>
            <h3 className="text-base font-bold text-slate-900">Update Employee Gross Salary</h3>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100 cursor-pointer"
            aria-label="Close modal"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        <form onSubmit={handleSubmit} className="p-6 space-y-4">
          {activeError && (
            <div className="p-3 rounded-xl bg-red-50 border border-red-200 text-xs text-red-800">
              {activeError}
            </div>
          )}

          <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200 text-sm">
            <p className="font-semibold text-slate-900">
              {employee.employeeName}{' '}
              <span className="font-mono text-xs text-teal-700">({employee.employeeCode})</span>
            </p>
            <p className="text-xs text-slate-500 mt-0.5">
              {employee.departmentName} · {employee.designation} · {employee.shift} Shift
            </p>
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Monthly Gross Salary (₹) <span className="text-red-500">*</span>
            </label>
            <input
              type="number"
              step="0.01"
              min="0.01"
              max="10000000"
              value={grossSalary}
              onChange={(e) => setGrossSalary(e.target.value)}
              className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
            />
          </div>

          <div className="p-3.5 rounded-xl bg-teal-50/50 border border-teal-100 grid grid-cols-3 gap-2 text-xs">
            <div>
              <p className="text-slate-500">Basic ({basicPct}%)</p>
              <p className="font-semibold text-slate-900">₹{Number(previewBasic).toLocaleString('en-IN')}</p>
            </div>
            <div>
              <p className="text-slate-500">HRA ({hraPct}%)</p>
              <p className="font-semibold text-slate-900">₹{Number(previewHra).toLocaleString('en-IN')}</p>
            </div>
            <div>
              <p className="text-slate-500">Special Bal.</p>
              <p className="font-semibold text-slate-900">₹{Number(previewSpecial).toLocaleString('en-IN')}</p>
            </div>
          </div>

          <div className="flex items-center justify-end gap-2 pt-2">
            <button
              type="button"
              onClick={onClose}
              disabled={isSubmitting}
              className="px-4 py-2 rounded-lg border border-slate-300 text-sm font-medium text-slate-700 hover:bg-slate-50 cursor-pointer"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={isSubmitting}
              className="inline-flex items-center gap-2 px-5 py-2 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700 disabled:opacity-60 cursor-pointer"
            >
              {isSubmitting && <Loader2 className="w-4 h-4 animate-spin" />}
              Update Salary
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
