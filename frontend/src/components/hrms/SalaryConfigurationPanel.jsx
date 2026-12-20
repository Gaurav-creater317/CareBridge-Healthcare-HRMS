import { useState } from 'react';
import { Loader2, Pencil, Save, X } from 'lucide-react';
import { formatDateTime } from '../../utils/dateUtils';

function NumberField({ label, suffix, value, onChange, disabled, min = 0, max, step = '0.01' }) {
  return (
    <div>
      <label className="block text-xs font-medium text-slate-600 mb-1">{label}</label>
      <div className="relative flex items-center">
        <input
          type="number"
          min={min}
          max={max}
          step={step}
          disabled={disabled}
          value={value}
          onChange={(e) => onChange(e.target.value)}
          className="w-full px-3 py-2 pr-14 rounded-lg border border-slate-300 text-sm disabled:bg-slate-50 disabled:text-slate-600 focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
        />
        {suffix && (
          <span className="absolute right-3 text-xs font-medium text-slate-400 pointer-events-none">
            {suffix}
          </span>
        )}
      </div>
    </div>
  );
}

function ToggleRow({ label, description, checked, onChange, disabled }) {
  return (
    <label className="flex items-start justify-between gap-4 cursor-pointer">
      <div>
        <p className="text-sm font-semibold text-slate-800">{label}</p>
        <p className="text-xs text-slate-500">{description}</p>
      </div>
      <input
        type="checkbox"
        checked={checked}
        disabled={disabled}
        onChange={(e) => onChange(e.target.checked)}
        className="mt-1 w-4 h-4 rounded border-slate-300 text-teal-600 focus:ring-teal-500 disabled:opacity-60"
      />
    </label>
  );
}

export default function SalaryConfigurationPanel({
  config,
  onSave,
  isSaving = false,
  backendError = '',
}) {
  const [isEditing, setIsEditing] = useState(false);
  const [form, setForm] = useState(config);
  const [clientError, setClientError] = useState('');

  if (!config) return null;

  const activeData = isEditing ? form : config;
  const basicPct = Number(activeData.basicPercent) || 0;
  const hraPct = Number(activeData.hraPercent) || 0;
  const specialPct = Number((100 - basicPct - hraPct).toFixed(2));
  const activeError = clientError || backendError;

  const startEditing = () => {
    setForm({ ...config });
    setClientError('');
    setIsEditing(true);
  };

  const cancelEditing = () => {
    setForm({ ...config });
    setClientError('');
    setIsEditing(false);
  };

  const updateField = (key, value) => {
    setForm((prev) => ({ ...prev, [key]: value }));
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    setClientError('');

    const payload = {
      configName: String(form.configName || '').trim(),
      basicPercent: Number(form.basicPercent),
      hraPercent: Number(form.hraPercent),
      otStartsAfterHours: Number(form.otStartsAfterHours),
      otMultiplier: Number(form.otMultiplier),
      nightShiftAllowance: Number(form.nightShiftAllowance),
      pfEnabled: Boolean(form.pfEnabled),
      pfRatePercent: Number(form.pfRatePercent),
      pfCapAmount: Number(form.pfCapAmount),
      esiEnabled: Boolean(form.esiEnabled),
      esiRatePercent: Number(form.esiRatePercent),
      esiGrossLimit: Number(form.esiGrossLimit),
      professionalTaxEnabled: Boolean(form.professionalTaxEnabled),
      professionalTaxAmount: Number(form.professionalTaxAmount),
      professionalTaxMinEarnings: Number(form.professionalTaxMinEarnings),
      tdsEnabled: Boolean(form.tdsEnabled),
      tdsStandardDeduction: Number(form.tdsStandardDeduction),
      tdsCessPercent: Number(form.tdsCessPercent),
    };

    if (payload.configName.length < 2) {
      setClientError('Configuration name must be at least 2 characters.');
      return;
    }

    if (payload.basicPercent < 0 || payload.hraPercent < 0 || payload.basicPercent + payload.hraPercent > 100) {
      setClientError('Basic % + HRA % must be non-negative and cannot exceed 100%.');
      return;
    }

    if (payload.otStartsAfterHours < 1 || payload.otStartsAfterHours > 24) {
      setClientError('OT starts after hours must be between 1 and 24.');
      return;
    }

    if (payload.otMultiplier < 1 || payload.otMultiplier > 10) {
      setClientError('OT multiplier must be between 1 and 10.');
      return;
    }

    const nonNegativeFields = [
      payload.nightShiftAllowance,
      payload.pfRatePercent,
      payload.pfCapAmount,
      payload.esiRatePercent,
      payload.esiGrossLimit,
      payload.professionalTaxAmount,
      payload.professionalTaxMinEarnings,
      payload.tdsStandardDeduction,
      payload.tdsCessPercent,
    ];
    if (nonNegativeFields.some((val) => !Number.isFinite(val) || val < 0)) {
      setClientError('All monetary amounts, limits, and rates must be valid non-negative numbers.');
      return;
    }

    const confirmed = window.confirm(
      'Save salary configuration changes? This will apply to future payroll setups without modifying historical payslips.'
    );
    if (!confirmed) return;

    const ok = await onSave(payload);
    if (ok) {
      setIsEditing(false);
    }
  };

  return (
    <form onSubmit={handleSubmit} className="space-y-5">
      <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <p className="text-sm font-semibold text-slate-900">
            Active Rule Set: <span className="text-teal-700">{config.configName}</span>
          </p>
          <p className="text-xs text-slate-500">
            Last updated: {formatDateTime(config.updatedAt)} · Configurable templates only (no payroll runs are created here).
          </p>
        </div>

        <div className="flex items-center gap-2">
          {!isEditing ? (
            <button
              type="button"
              onClick={startEditing}
              className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-teal-600 text-white text-xs font-semibold hover:bg-teal-700 cursor-pointer"
            >
              <Pencil className="w-3.5 h-3.5" />
              Edit Configuration
            </button>
          ) : (
            <>
              <button
                type="button"
                onClick={cancelEditing}
                disabled={isSaving}
                className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-lg border border-slate-300 text-xs font-medium text-slate-700 hover:bg-slate-50 cursor-pointer"
              >
                <X className="w-3.5 h-3.5" />
                Cancel
              </button>
              <button
                type="submit"
                disabled={isSaving}
                className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-teal-600 text-white text-xs font-semibold hover:bg-teal-700 disabled:opacity-60 cursor-pointer"
              >
                {isSaving ? (
                  <Loader2 className="w-3.5 h-3.5 animate-spin" />
                ) : (
                  <Save className="w-3.5 h-3.5" />
                )}
                Save Configuration
              </button>
            </>
          )}
        </div>
      </div>

      {activeError && (
        <div className="p-3.5 rounded-xl bg-red-50 border border-red-200 text-xs text-red-800">
          {activeError}
        </div>
      )}

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-5">
        <div className="space-y-5">
          <div className="bg-white border border-slate-200 rounded-xl p-5 shadow-xs space-y-4">
            <div>
              <h3 className="text-sm font-bold text-slate-900">Earnings Structure</h3>
              <p className="text-xs text-slate-500">
                Percentage split applied to each employee&apos;s Monthly Gross Salary.
              </p>
            </div>

            <div>
              <label className="block text-xs font-medium text-slate-600 mb-1">
                Configuration Name
              </label>
              <input
                type="text"
                maxLength={100}
                disabled={!isEditing}
                value={activeData.configName}
                onChange={(e) => updateField('configName', e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm disabled:bg-slate-50 disabled:text-slate-600 focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
              <NumberField
                label="Basic (%)"
                suffix="%"
                max={100}
                disabled={!isEditing}
                value={activeData.basicPercent}
                onChange={(v) => updateField('basicPercent', v)}
              />
              <NumberField
                label="HRA (%)"
                suffix="%"
                max={100}
                disabled={!isEditing}
                value={activeData.hraPercent}
                onChange={(v) => updateField('hraPercent', v)}
              />
              <NumberField
                label="Special Allowance"
                suffix="%"
                disabled
                value={specialPct}
                onChange={() => {}}
              />
            </div>

            {specialPct < 0 && (
              <div className="p-2.5 rounded-lg bg-amber-50 border border-amber-200 text-xs text-amber-800">
                Basic % + HRA % exceeds 100%. Reduce one of them before saving.
              </div>
            )}
          </div>

          <div className="bg-white border border-slate-200 rounded-xl p-5 shadow-xs space-y-4">
            <div>
              <h3 className="text-sm font-bold text-slate-900">Overtime &amp; Night Shift Rules</h3>
              <p className="text-xs text-slate-500">
                Configures overtime threshold, hourly multiplier, and night shift allowance.
              </p>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
              <NumberField
                label="OT Starts After"
                suffix="hrs/day"
                min={1}
                max={24}
                step="0.5"
                disabled={!isEditing}
                value={activeData.otStartsAfterHours}
                onChange={(v) => updateField('otStartsAfterHours', v)}
              />
              <NumberField
                label="OT Multiplier"
                suffix="x rate"
                min={1}
                max={10}
                step="0.25"
                disabled={!isEditing}
                value={activeData.otMultiplier}
                onChange={(v) => updateField('otMultiplier', v)}
              />
              <NumberField
                label="Night Shift Allowance"
                suffix="₹/shift"
                min={0}
                max={100000}
                disabled={!isEditing}
                value={activeData.nightShiftAllowance}
                onChange={(v) => updateField('nightShiftAllowance', v)}
              />
            </div>
          </div>
        </div>

        <div className="bg-white border border-slate-200 rounded-xl p-5 shadow-xs space-y-5">
          <div>
            <h3 className="text-sm font-bold text-slate-900">Statutory Deduction Settings</h3>
            <p className="text-xs text-slate-500">
              Enable or disable configurable statutory rules used during payroll processing.
            </p>
          </div>

          <div className="space-y-3 pb-4 border-b border-slate-100">
            <ToggleRow
              label="Provident Fund (PF)"
              description={activeData.pfEnabled ? 'Enabled in salary rules' : 'Disabled'}
              checked={Boolean(activeData.pfEnabled)}
              disabled={!isEditing}
              onChange={(v) => updateField('pfEnabled', v)}
            />
            <div className={`grid grid-cols-2 gap-3 ${!activeData.pfEnabled ? 'opacity-50' : ''}`}>
              <NumberField
                label="PF Rate (% of Basic)"
                suffix="%"
                max={100}
                disabled={!isEditing || !activeData.pfEnabled}
                value={activeData.pfRatePercent}
                onChange={(v) => updateField('pfRatePercent', v)}
              />
              <NumberField
                label="Monthly PF Cap"
                suffix="₹/mo"
                disabled={!isEditing || !activeData.pfEnabled}
                value={activeData.pfCapAmount}
                onChange={(v) => updateField('pfCapAmount', v)}
              />
            </div>
          </div>

          <div className="space-y-3 pb-4 border-b border-slate-100">
            <ToggleRow
              label="Employee State Insurance (ESI)"
              description={activeData.esiEnabled ? 'Enabled in salary rules' : 'Disabled'}
              checked={Boolean(activeData.esiEnabled)}
              disabled={!isEditing}
              onChange={(v) => updateField('esiEnabled', v)}
            />
            <div className={`grid grid-cols-2 gap-3 ${!activeData.esiEnabled ? 'opacity-50' : ''}`}>
              <NumberField
                label="ESI Rate"
                suffix="%"
                max={100}
                disabled={!isEditing || !activeData.esiEnabled}
                value={activeData.esiRatePercent}
                onChange={(v) => updateField('esiRatePercent', v)}
              />
              <NumberField
                label="Gross Wage Limit"
                suffix="₹"
                disabled={!isEditing || !activeData.esiEnabled}
                value={activeData.esiGrossLimit}
                onChange={(v) => updateField('esiGrossLimit', v)}
              />
            </div>
          </div>

          <div className="space-y-3 pb-4 border-b border-slate-100">
            <ToggleRow
              label="Professional Tax (PT)"
              description={activeData.professionalTaxEnabled ? 'Enabled in salary rules' : 'Disabled'}
              checked={Boolean(activeData.professionalTaxEnabled)}
              disabled={!isEditing}
              onChange={(v) => updateField('professionalTaxEnabled', v)}
            />
            <div className={`grid grid-cols-2 gap-3 ${!activeData.professionalTaxEnabled ? 'opacity-50' : ''}`}>
              <NumberField
                label="PT Amount"
                suffix="₹/mo"
                disabled={!isEditing || !activeData.professionalTaxEnabled}
                value={activeData.professionalTaxAmount}
                onChange={(v) => updateField('professionalTaxAmount', v)}
              />
              <NumberField
                label="Minimum Earnings"
                suffix="₹"
                disabled={!isEditing || !activeData.professionalTaxEnabled}
                value={activeData.professionalTaxMinEarnings}
                onChange={(v) => updateField('professionalTaxMinEarnings', v)}
              />
            </div>
          </div>

          <div className="space-y-3">
            <ToggleRow
              label="Tax Deducted at Source (TDS)"
              description={activeData.tdsEnabled ? 'Enabled in salary rules' : 'Disabled'}
              checked={Boolean(activeData.tdsEnabled)}
              disabled={!isEditing}
              onChange={(v) => updateField('tdsEnabled', v)}
            />
            <div className={`grid grid-cols-2 gap-3 ${!activeData.tdsEnabled ? 'opacity-50' : ''}`}>
              <NumberField
                label="Standard Deduction"
                suffix="₹/yr"
                disabled={!isEditing || !activeData.tdsEnabled}
                value={activeData.tdsStandardDeduction}
                onChange={(v) => updateField('tdsStandardDeduction', v)}
              />
              <NumberField
                label="Education & Health Cess"
                suffix="%"
                max={100}
                disabled={!isEditing || !activeData.tdsEnabled}
                value={activeData.tdsCessPercent}
                onChange={(v) => updateField('tdsCessPercent', v)}
              />
            </div>
          </div>
        </div>
      </div>
    </form>
  );
}
