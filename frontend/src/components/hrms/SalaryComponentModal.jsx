import { useState } from 'react';
import { Layers, Loader2, X } from 'lucide-react';

const COMPONENT_TYPES = ['Earning', 'Deduction'];
const CALCULATION_MODES = [
  { value: 'Fixed', label: 'Fixed Amount (₹ / month)' },
  { value: 'PercentOfGross', label: '% of Monthly Gross' },
];

export default function SalaryComponentModal({
  component = null,
  onClose,
  onSubmit,
  isSubmitting = false,
  backendError = '',
}) {
  const isEdit = Boolean(component);
  const [name, setName] = useState(component?.name || '');
  const [componentType, setComponentType] = useState(component?.componentType || 'Earning');
  const [calculationMode, setCalculationMode] = useState(component?.calculationMode || 'Fixed');
  const [value, setValue] = useState(
    component?.value !== undefined && component?.value !== null ? String(component.value) : ''
  );
  const [isActive, setIsActive] = useState(component?.isActive ?? true);
  const [clientError, setClientError] = useState('');

  const activeError = clientError || backendError;

  const handleSubmit = (e) => {
    e.preventDefault();
    setClientError('');

    const trimmedName = name.trim();
    if (trimmedName.length < 2) {
      setClientError('Component name must be at least 2 characters.');
      return;
    }

    const numericValue = Number(value);
    if (!Number.isFinite(numericValue) || numericValue <= 0) {
      setClientError('Value must be greater than zero.');
      return;
    }

    if (calculationMode === 'PercentOfGross' && numericValue > 100) {
      setClientError('Percentage value cannot exceed 100%.');
      return;
    }

    onSubmit({
      name: trimmedName,
      componentType,
      calculationMode,
      value: numericValue,
      isActive,
    });
  };

  return (
    <div className="fixed inset-0 z-50 bg-slate-900/50 flex items-center justify-center p-4">
      <div className="bg-white rounded-2xl border border-slate-200 max-w-md w-full shadow-xl overflow-hidden">
        <div className="px-6 py-4 border-b border-slate-200 flex items-center justify-between">
          <div className="flex items-center gap-2.5">
            <div className="w-8 h-8 rounded-lg bg-teal-50 text-teal-600 flex items-center justify-center">
              <Layers className="w-4 h-4" />
            </div>
            <h3 className="text-base font-bold text-slate-900">
              {isEdit ? 'Edit Salary Component' : 'Add Salary Component'}
            </h3>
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

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Component Name <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              maxLength={100}
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="e.g. Medical Allowance or Canteen Recovery"
              className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
            />
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">
                Component Type <span className="text-red-500">*</span>
              </label>
              <select
                value={componentType}
                onChange={(e) => setComponentType(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
              >
                {COMPONENT_TYPES.map((type) => (
                  <option key={type} value={type}>
                    {type}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">
                Calculation Type <span className="text-red-500">*</span>
              </label>
              <select
                value={calculationMode}
                onChange={(e) => setCalculationMode(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
              >
                {CALCULATION_MODES.map((m) => (
                  <option key={m.value} value={m.value}>
                    {m.label}
                  </option>
                ))}
              </select>
            </div>
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              {calculationMode === 'PercentOfGross' ? 'Percentage (%)' : 'Amount (₹ / month)'}{' '}
              <span className="text-red-500">*</span>
            </label>
            <input
              type="number"
              step="0.01"
              min="0.01"
              max={calculationMode === 'PercentOfGross' ? '100' : '10000000'}
              value={value}
              onChange={(e) => setValue(e.target.value)}
              placeholder={calculationMode === 'PercentOfGross' ? 'e.g. 5' : 'e.g. 1500'}
              className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
            />
          </div>

          <label className="flex items-center gap-2.5 text-sm text-slate-700 cursor-pointer">
            <input
              type="checkbox"
              checked={isActive}
              onChange={(e) => setIsActive(e.target.checked)}
              className="w-4 h-4 rounded border-slate-300 text-teal-600 focus:ring-teal-500"
            />
            <span>Active (enabled for future salary calculation)</span>
          </label>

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
              {isEdit ? 'Save Component' : 'Add Component'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
