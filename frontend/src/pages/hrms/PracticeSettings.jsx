import { useCallback, useEffect, useState } from 'react';
import { Building2, Loader2, Save, Settings } from 'lucide-react';
import identityService from '../../services/identityService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';
import { formatDateTime } from '../../utils/dateUtils';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import ErrorState from '../../components/common/ErrorState';

export default function PracticeSettings() {
  const { showSuccess } = useToast();
  const [formValues, setFormValues] = useState(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');
  const [saveError, setSaveError] = useState('');

  const fetchSettings = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await identityService.getPracticeSettings();
      setFormValues(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load practice settings.'));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchSettings();
  }, [fetchSettings]);

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (!formValues) return;

    setSaveError('');
    setSaving(true);
    try {
      const updated = await identityService.updatePracticeSettings({
        practiceName: formValues.practiceName,
        specialty: formValues.specialty,
        phone: formValues.phone || null,
        email: formValues.email || null,
        address: formValues.address || null,
        city: formValues.city || null,
        state: formValues.state || null,
        postalCode: formValues.postalCode || null,
        country: formValues.country,
        timeZone: formValues.timeZone,
        clinicalInteropStatus: formValues.clinicalInteropStatus,
        clearinghouseStatus: formValues.clearinghouseStatus,
        isActive: formValues.isActive,
      });
      setFormValues(updated);
      showSuccess('Practice settings updated and logged in Audit Logs.');
    } catch (err) {
      setSaveError(getApiErrorMessage(err, 'Failed to update practice settings.'));
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return <LoadingSpinner label="Loading practice settings..." />;
  }

  if (error || !formValues) {
    return <ErrorState title="Practice Settings Unavailable" message={error} onRetry={fetchSettings} />;
  }

  const updateField = (key, value) => {
    setFormValues((prev) => ({ ...prev, [key]: value }));
  };

  return (
    <div className="space-y-6">
      <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-xs flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div className="flex items-start gap-3">
          <div className="w-10 h-10 rounded-xl bg-teal-50 text-teal-700 border border-teal-200 flex items-center justify-center shrink-0">
            <Settings className="w-5 h-5" />
          </div>
          <div>
            <h2 className="text-lg font-bold text-slate-900">Practice Settings</h2>
            <p className="text-xs text-slate-500 mt-0.5">
              Organization profile, timezone, interoperability readiness, and clearinghouse status stored in auth.PracticeSettings.
            </p>
          </div>
        </div>
        {formValues.updatedAt && (
          <span className="text-xs text-slate-500">Last updated: {formatDateTime(formValues.updatedAt)}</span>
        )}
      </div>

      <form onSubmit={handleSubmit} className="bg-white border border-slate-200 rounded-2xl p-6 shadow-xs space-y-5">
        {saveError && (
          <div className="p-3.5 rounded-xl bg-red-50 border border-red-200 text-xs text-red-800">
            {saveError}
          </div>
        )}

        <div className="flex items-center gap-2 text-sm font-bold text-slate-800 border-b border-slate-200 pb-2">
          <Building2 className="w-4 h-4 text-teal-600" />
          Organization Details
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">Practice Name *</label>
            <input
              type="text"
              required
              value={formValues.practiceName}
              onChange={(e) => updateField('practiceName', e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">Specialty *</label>
            <input
              type="text"
              required
              value={formValues.specialty}
              onChange={(e) => updateField('specialty', e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">Phone</label>
            <input
              type="text"
              value={formValues.phone || ''}
              onChange={(e) => updateField('phone', e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">Contact Email</label>
            <input
              type="email"
              value={formValues.email || ''}
              onChange={(e) => updateField('email', e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>
          <div className="md:col-span-2">
            <label className="block text-xs font-semibold text-slate-700 mb-1">Street Address</label>
            <input
              type="text"
              value={formValues.address || ''}
              onChange={(e) => updateField('address', e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">City</label>
            <input
              type="text"
              value={formValues.city || ''}
              onChange={(e) => updateField('city', e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">State</label>
            <input
              type="text"
              value={formValues.state || ''}
              onChange={(e) => updateField('state', e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">Postal Code</label>
            <input
              type="text"
              value={formValues.postalCode || ''}
              onChange={(e) => updateField('postalCode', e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">Country *</label>
            <input
              type="text"
              required
              value={formValues.country}
              onChange={(e) => updateField('country', e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">Time Zone *</label>
            <input
              type="text"
              required
              value={formValues.timeZone}
              onChange={(e) => updateField('timeZone', e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">Clinical Interoperability Status *</label>
            <input
              type="text"
              required
              value={formValues.clinicalInteropStatus}
              onChange={(e) => updateField('clinicalInteropStatus', e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>
          <div>
            <label className="block text-xs font-semibold text-slate-700 mb-1">Electronic Claims Clearinghouse *</label>
            <input
              type="text"
              required
              value={formValues.clearinghouseStatus}
              onChange={(e) => updateField('clearinghouseStatus', e.target.value)}
              className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
            />
          </div>
        </div>

        <label className="flex items-center gap-2 text-sm text-slate-700">
          <input
            type="checkbox"
            checked={formValues.isActive}
            onChange={(e) => updateField('isActive', e.target.checked)}
            className="rounded border-slate-300 text-teal-600"
          />
          Practice Active
        </label>

        <div className="flex justify-end">
          <button
            type="submit"
            disabled={saving}
            className="inline-flex items-center gap-2 px-5 py-2.5 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700 disabled:opacity-60 cursor-pointer"
          >
            {saving ? <Loader2 className="w-4 h-4 animate-spin" /> : <Save className="w-4 h-4" />}
            Save Practice Settings
          </button>
        </div>
      </form>
    </div>
  );
}
