import { useCallback, useEffect, useState } from 'react';
import { Pill, Plus, Search, X } from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import clinicalService from '../../services/clinicalService';
import patientService from '../../services/patientService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';
import { formatDateTime } from '../../utils/dateUtils';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';
import Pagination from '../../components/common/Pagination';

export default function PrescriptionsPage() {
  const { user } = useAuth();
  const { showSuccess, showError } = useToast();
  const canPrescribe = user?.role === 'Doctor';

  const [data, setData] = useState({ items: [], totalCount: 0, page: 1, pageSize: 15, totalPages: 1 });
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [modalOpen, setModalOpen] = useState(false);
  const [patients, setPatients] = useState([]);
  const [encounters, setEncounters] = useState([]);
  const [form, setForm] = useState({
    patientId: '',
    encounterId: '',
    medicationName: '',
    dosage: '',
    directions: '',
    frequency: 'Once daily',
    duration: '30 days',
    pharmacyName: 'CVS Pharmacy',
  });

  const fetchPrescriptions = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await clinicalService.getPrescriptions({ page, pageSize: 15, search });
      setData(res);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load prescriptions.'));
    } finally {
      setLoading(false);
    }
  }, [page, search]);

  useEffect(() => {
    fetchPrescriptions();
  }, [fetchPrescriptions]);

  const openModal = async () => {
    setModalOpen(true);
    try {
      const [patRes, encRes] = await Promise.all([
        patientService.getPatients({ page: 1, pageSize: 50 }),
        clinicalService.getEncounters({ page: 1, pageSize: 30 }),
      ]);
      setPatients(patRes.items || []);
      setEncounters(encRes.items || []);
      if (patRes.items?.[0]?.id) {
        setForm((prev) => ({ ...prev, patientId: String(patRes.items[0].id) }));
      }
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to load patient list.'));
    }
  };

  const handleCreate = async (e) => {
    e.preventDefault();
    try {
      await clinicalService.createPrescription({
        patientId: Number(form.patientId),
        encounterId: form.encounterId ? Number(form.encounterId) : null,
        medicationName: form.medicationName,
        dosage: form.dosage,
        directions: form.directions,
        frequency: form.frequency,
        duration: form.duration,
        pharmacyName: form.pharmacyName,
      });
      showSuccess('Prescription issued and sent.');
      setModalOpen(false);
      fetchPrescriptions();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to create prescription.'));
    }
  };

  const handleStatusChange = async (id, status) => {
    try {
      await clinicalService.updatePrescriptionStatus(id, status);
      showSuccess(`Prescription marked ${status}.`);
      fetchPrescriptions();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to update prescription status.'));
    }
  };

  return (
    <div className="space-y-5">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-[#17253b]">Prescriptions</h1>
          <p className="text-sm text-[#718096]">Medication orders authored by authorized Physicians.</p>
        </div>
        {canPrescribe && (
          <button
            type="button"
            onClick={openModal}
            className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-[#2563eb] text-white text-sm font-semibold hover:brightness-95 cursor-pointer self-start sm:self-auto"
          >
            <Plus className="w-4 h-4" />
            New Prescription
          </button>
        )}
      </div>

      <div className="bg-white border border-[#e5ebf2] rounded-xl shadow-xs overflow-hidden">
        <div className="p-4 border-b border-[#e5ebf2]">
          <div className="relative max-w-md">
            <Search className="w-4 h-4 text-[#8491a3] absolute left-3 top-1/2 -translate-y-1/2" />
            <input
              type="text"
              value={search}
              onChange={(e) => {
                setSearch(e.target.value);
                setPage(1);
              }}
              placeholder="Search patient, medication, code, or pharmacy..."
              className="w-full pl-9 pr-3 py-2 text-sm border border-[#e5ebf2] rounded-lg"
            />
          </div>
        </div>

        {loading ? (
          <div className="p-8"><LoadingSpinner label="Loading prescriptions..." /></div>
        ) : error ? (
          <div className="p-6"><ErrorState title="Prescriptions Error" message={error} onRetry={fetchPrescriptions} /></div>
        ) : data.items.length === 0 ? (
          <div className="p-8"><EmptyState icon={Pill} title="No prescriptions found" description="Prescriptions issued by Doctors appear here." /></div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-[#f9fbfd] text-[10px] uppercase tracking-wider text-[#8491a3] border-b border-[#e5ebf2]">
                    <th className="py-3 px-4">Rx Code</th>
                    <th className="py-3 px-4">Patient</th>
                    <th className="py-3 px-4">Medication</th>
                    <th className="py-3 px-4">Directions & Duration</th>
                    <th className="py-3 px-4">Pharmacy</th>
                    <th className="py-3 px-4">Prescriber</th>
                    <th className="py-3 px-4">Status</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#f0f3f7]">
                  {data.items.map((rx) => (
                    <tr key={rx.id} className="hover:bg-slate-50/70">
                      <td className="py-3 px-4 font-mono font-semibold">{rx.prescriptionCode}</td>
                      <td className="py-3 px-4">
                        <p className="font-semibold text-[#17253b]">{rx.patientName}</p>
                        <p className="text-[11px] text-[#718096]">{rx.patientCode}</p>
                      </td>
                      <td className="py-3 px-4 font-semibold">{rx.medicationName} ({rx.dosage})</td>
                      <td className="py-3 px-4">
                        <p>{rx.directions}</p>
                        <p className="text-[11px] text-[#718096]">{rx.frequency} · {rx.duration}</p>
                      </td>
                      <td className="py-3 px-4">{rx.pharmacyName}</td>
                      <td className="py-3 px-4">
                        <p>{rx.prescribedByName}</p>
                        <p className="text-[11px] text-[#718096]">{formatDateTime(rx.prescribedAtUtc)}</p>
                      </td>
                      <td className="py-3 px-4">
                        {canPrescribe || user?.role === 'Admin' ? (
                          <select
                            value={rx.status}
                            onChange={(e) => handleStatusChange(rx.id, e.target.value)}
                            className="px-2 py-1 rounded border border-[#e5ebf2] bg-white font-semibold"
                          >
                            <option value="Pending">Pending</option>
                            <option value="Sent">Sent</option>
                            <option value="Dispensed">Dispensed</option>
                            <option value="Cancelled">Cancelled</option>
                          </select>
                        ) : (
                          <span className="px-2.5 py-0.5 rounded-full bg-[#e8f7f0] text-[#137a52] font-semibold">
                            {rx.status}
                          </span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="p-4 border-t border-[#e5ebf2]">
              <Pagination page={data.page} totalPages={data.totalPages || 1} totalCount={data.totalCount} pageSize={data.pageSize} onPageChange={setPage} />
            </div>
          </>
        )}
      </div>

      {modalOpen && (
        <div className="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl w-full max-w-lg shadow-xl border border-[#e5ebf2] overflow-hidden">
            <div className="px-5 py-4 border-b border-[#e5ebf2] flex items-center justify-between">
              <h3 className="text-base font-bold text-[#17253b]">Issue New Prescription</h3>
              <button type="button" onClick={() => setModalOpen(false)} className="p-1 text-slate-400 cursor-pointer"><X className="w-5 h-5" /></button>
            </div>
            <form onSubmit={handleCreate} className="p-5 grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
              <div>
                <label className="block font-semibold mb-1">Patient *</label>
                <select required value={form.patientId} onChange={(e) => setForm({ ...form, patientId: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white">
                  {patients.map((p) => (
                    <option key={p.id} value={p.id}>{p.patientCode} — {p.fullName}</option>
                  ))}
                </select>
              </div>
              <div>
                <label className="block font-semibold mb-1">Encounter (Optional)</label>
                <select value={form.encounterId} onChange={(e) => setForm({ ...form, encounterId: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white">
                  <option value="">None</option>
                  {encounters.filter((e) => String(e.patientId) === form.patientId).map((e) => (
                    <option key={e.id} value={e.id}>{e.encounterCode} ({e.visitType})</option>
                  ))}
                </select>
              </div>
              <div>
                <label className="block font-semibold mb-1">Medication Name *</label>
                <input required placeholder="e.g. Lisinopril 10 mg" value={form.medicationName} onChange={(e) => setForm({ ...form, medicationName: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Dosage *</label>
                <input required placeholder="e.g. 10 mg" value={form.dosage} onChange={(e) => setForm({ ...form, dosage: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div className="sm:col-span-2">
                <label className="block font-semibold mb-1">Directions *</label>
                <input required placeholder="e.g. Take 1 tablet by mouth daily" value={form.directions} onChange={(e) => setForm({ ...form, directions: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Frequency *</label>
                <input required value={form.frequency} onChange={(e) => setForm({ ...form, frequency: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Duration *</label>
                <input required value={form.duration} onChange={(e) => setForm({ ...form, duration: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div className="sm:col-span-2">
                <label className="block font-semibold mb-1">Pharmacy *</label>
                <input required value={form.pharmacyName} onChange={(e) => setForm({ ...form, pharmacyName: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div className="sm:col-span-2 flex justify-end gap-2 pt-2">
                <button type="button" onClick={() => setModalOpen(false)} className="px-4 py-2 rounded-lg border border-[#e5ebf2] font-semibold cursor-pointer">Cancel</button>
                <button type="submit" className="px-4 py-2 rounded-lg bg-[#2563eb] text-white font-semibold cursor-pointer">Send Prescription</button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
