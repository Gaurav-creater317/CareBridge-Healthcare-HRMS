import { useCallback, useEffect, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Activity, FileText, HeartPulse, Plus, Search, X } from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import clinicalService from '../../services/clinicalService';
import patientService from '../../services/patientService';
import appointmentService from '../../services/appointmentService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';
import { formatDate, getTodayIsoDate } from '../../utils/dateUtils';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';
import Pagination from '../../components/common/Pagination';

export default function EncountersPage() {
  const { user } = useAuth();
  const navigate = useNavigate();
  const { showSuccess, showError } = useToast();
  const isDoctor = user?.role === 'Doctor';
  const canRecordVitals = ['Doctor', 'Nurse'].includes(user?.role);

  const [data, setData] = useState({ items: [], totalCount: 0, page: 1, pageSize: 15, totalPages: 1 });
  const [page, setPage] = useState(1);
  const [statusFilter, setStatusFilter] = useState('');
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [startOpen, setStartOpen] = useState(false);
  const [patients, setPatients] = useState([]);
  const [providers, setProviders] = useState([]);
  const [encForm, setEncForm] = useState({
    patientId: '',
    providerUserId: '',
    visitType: 'Office visit',
    encounterDate: getTodayIsoDate(),
    chiefComplaint: '',
  });

  const [vitalsEncounter, setVitalsEncounter] = useState(null);
  const [vitalsForm, setVitalsForm] = useState({
    bloodPressure: '120/80',
    heartRate: 72,
    temperatureF: 98.6,
    respiratoryRate: 16,
    spo2Percent: 98,
    heightCm: 170,
    weightKg: 70,
  });

  const fetchEncounters = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await clinicalService.getEncounters({ page, pageSize: 15, status: statusFilter, search });
      setData(res);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load encounters.'));
    } finally {
      setLoading(false);
    }
  }, [page, statusFilter, search]);

  useEffect(() => {
    fetchEncounters();
  }, [fetchEncounters]);

  const openStartModal = async () => {
    setStartOpen(true);
    try {
      const [patRes, provRes] = await Promise.all([
        patientService.getPatients({ page: 1, pageSize: 50 }),
        appointmentService.getProviders(),
      ]);
      setPatients(patRes.items || []);
      setProviders(provRes || []);
      const defaultProviderId = isDoctor && user?.id ? user.id : provRes?.[0]?.id;
      setEncForm((prev) => ({
        ...prev,
        patientId: patRes.items?.[0]?.id ? String(patRes.items[0].id) : '',
        providerUserId: defaultProviderId ? String(defaultProviderId) : '',
      }));
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to load patients/providers.'));
    }
  };

  const handleStartEncounter = async (e) => {
    e.preventDefault();
    try {
      const created = await clinicalService.createEncounter({
        patientId: Number(encForm.patientId),
        providerUserId: Number(encForm.providerUserId),
        visitType: encForm.visitType,
        encounterDate: encForm.encounterDate,
        chiefComplaint: encForm.chiefComplaint || null,
      });
      showSuccess(`Encounter ${created.encounterCode} created.`);
      setStartOpen(false);
      fetchEncounters();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to start encounter.'));
    }
  };

  const handleSaveVitals = async (e) => {
    e.preventDefault();
    if (!vitalsEncounter) return;
    try {
      await clinicalService.recordVital({
        encounterId: vitalsEncounter.id,
        bloodPressure: vitalsForm.bloodPressure,
        heartRate: Number(vitalsForm.heartRate),
        temperatureF: Number(vitalsForm.temperatureF),
        respiratoryRate: Number(vitalsForm.respiratoryRate),
        spo2Percent: Number(vitalsForm.spo2Percent),
        heightCm: vitalsForm.heightCm ? Number(vitalsForm.heightCm) : null,
        weightKg: vitalsForm.weightKg ? Number(vitalsForm.weightKg) : null,
      });
      showSuccess(`Vitals recorded for ${vitalsEncounter.encounterCode}.`);
      setVitalsEncounter(null);
      fetchEncounters();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to record vitals.'));
    }
  };

  return (
    <div className="space-y-5">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-[#17253b]">Encounters</h1>
          <p className="text-sm text-[#718096]">Manage patient visits, rooming vitals, and clinical SOAP workflows.</p>
        </div>
        <button
          type="button"
          onClick={openStartModal}
          className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-[#2563eb] text-white text-sm font-semibold hover:brightness-95 cursor-pointer self-start sm:self-auto"
        >
          <Plus className="w-4 h-4" />
          Start Encounter
        </button>
      </div>

      <div className="bg-white border border-[#e5ebf2] rounded-xl shadow-xs overflow-hidden">
        <div className="p-4 border-b border-[#e5ebf2] flex flex-col sm:flex-row gap-3">
          <div className="relative flex-1">
            <Search className="w-4 h-4 text-[#8491a3] absolute left-3 top-1/2 -translate-y-1/2" />
            <input
              type="text"
              value={search}
              onChange={(e) => {
                setSearch(e.target.value);
                setPage(1);
              }}
              placeholder="Search patient, encounter code, or provider..."
              className="w-full pl-9 pr-3 py-2 text-sm border border-[#e5ebf2] rounded-lg"
            />
          </div>
          <select
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value);
              setPage(1);
            }}
            className="px-3 py-2 text-sm border border-[#e5ebf2] rounded-lg bg-white"
          >
            <option value="">All Statuses</option>
            <option value="Open">Open</option>
            <option value="Roomed">Roomed</option>
            <option value="InProgress">In Progress</option>
            <option value="Completed">Completed</option>
          </select>
        </div>

        {loading ? (
          <div className="p-8"><LoadingSpinner label="Loading encounters..." /></div>
        ) : error ? (
          <div className="p-6"><ErrorState title="Encounters Error" message={error} onRetry={fetchEncounters} /></div>
        ) : data.items.length === 0 ? (
          <div className="p-8"><EmptyState icon={Activity} title="No encounters yet" description="Start an encounter to record vitals and SOAP notes." /></div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-[#f9fbfd] text-[10px] uppercase tracking-wider text-[#8491a3] border-b border-[#e5ebf2]">
                    <th className="py-3 px-4">Patient</th>
                    <th className="py-3 px-4">Visit Type</th>
                    <th className="py-3 px-4">Provider</th>
                    <th className="py-3 px-4">Encounter Date</th>
                    <th className="py-3 px-4">Visit / Note Status</th>
                    <th className="py-3 px-4 text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#f0f3f7]">
                  {data.items.map((enc) => (
                    <tr key={enc.id} className="hover:bg-slate-50/70">
                      <td className="py-3 px-4">
                        <p className="font-semibold text-[#17253b]">{enc.patientName}</p>
                        <p className="text-[11px] text-[#718096] font-mono">{enc.encounterCode} · {enc.patientCode}</p>
                      </td>
                      <td className="py-3 px-4">{enc.visitType}</td>
                      <td className="py-3 px-4">{enc.providerName}</td>
                      <td className="py-3 px-4">{formatDate(enc.encounterDate)}</td>
                      <td className="py-3 px-4">
                        <div className="flex flex-wrap gap-1.5">
                          <span className="px-2 py-0.5 rounded-full bg-slate-100 text-slate-700 font-semibold">{enc.status}</span>
                          <span
                            className={`px-2 py-0.5 rounded-full font-semibold ${
                              enc.soapStatus === 'Signed'
                                ? 'bg-[#e8f7f0] text-[#137a52]'
                                : 'bg-[#fff5df] text-[#9a650d]'
                            }`}
                          >
                            {enc.soapStatus === 'Signed' ? 'Signed' : 'Pending signature'}
                          </span>
                        </div>
                      </td>
                      <td className="py-3 px-4 text-right">
                        <div className="flex items-center justify-end gap-2">
                          {canRecordVitals && (
                            <button
                              type="button"
                              onClick={() => setVitalsEncounter(enc)}
                              className="inline-flex items-center gap-1 px-2.5 py-1 rounded border border-[#e5ebf2] text-[#34445c] hover:bg-slate-100 font-semibold cursor-pointer"
                            >
                              <HeartPulse className="w-3 h-3 text-rose-600" />
                              Vitals
                            </button>
                          )}
                          <button
                            type="button"
                            onClick={() => navigate(`/care/soap-notes?encounterId=${enc.id}`)}
                            className="inline-flex items-center gap-1 px-2.5 py-1 rounded bg-[#eef4ff] text-[#2458bd] hover:brightness-95 font-semibold cursor-pointer"
                          >
                            <FileText className="w-3 h-3" />
                            {enc.soapStatus === 'Signed' ? 'View Note' : 'Open SOAP Note'}
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <div className="p-4 border-t border-[#e5ebf2]">
              <Pagination
                page={data.page}
                totalPages={data.totalPages || 1}
                totalCount={data.totalCount}
                pageSize={data.pageSize}
                onPageChange={setPage}
              />
            </div>
          </>
        )}
      </div>

      {startOpen && (
        <div className="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl w-full max-w-md shadow-xl border border-[#e5ebf2] overflow-hidden">
            <div className="px-5 py-4 border-b border-[#e5ebf2] flex items-center justify-between">
              <h3 className="text-base font-bold text-[#17253b]">Start Clinical Encounter</h3>
              <button type="button" onClick={() => setStartOpen(false)} className="p-1 text-slate-400 cursor-pointer"><X className="w-5 h-5" /></button>
            </div>
            <form onSubmit={handleStartEncounter} className="p-5 space-y-3 text-xs">
              <div>
                <label className="block font-semibold mb-1">Patient *</label>
                <select required value={encForm.patientId} onChange={(e) => setEncForm({ ...encForm, patientId: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white">
                  {patients.map((p) => (
                    <option key={p.id} value={p.id}>{p.patientCode} — {p.fullName}</option>
                  ))}
                </select>
              </div>
              <div>
                <label className="block font-semibold mb-1">Provider (Doctor) *</label>
                <select
                  required
                  disabled={isDoctor}
                  value={encForm.providerUserId}
                  onChange={(e) => setEncForm({ ...encForm, providerUserId: e.target.value })}
                  className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white disabled:bg-slate-100 disabled:text-slate-600"
                >
                  {providers.map((d) => (
                    <option key={d.id} value={d.id}>{d.fullName}</option>
                  ))}
                </select>
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold mb-1">Visit Type *</label>
                  <select value={encForm.visitType} onChange={(e) => setEncForm({ ...encForm, visitType: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white">
                    <option>Office visit</option>
                    <option>Annual wellness</option>
                    <option>Follow-up</option>
                    <option>Acute visit</option>
                    <option>Telehealth</option>
                  </select>
                </div>
                <div>
                  <label className="block font-semibold mb-1">Date *</label>
                  <input required type="date" value={encForm.encounterDate} onChange={(e) => setEncForm({ ...encForm, encounterDate: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
                </div>
              </div>
              <div>
                <label className="block font-semibold mb-1">Chief Complaint</label>
                <input value={encForm.chiefComplaint} onChange={(e) => setEncForm({ ...encForm, chiefComplaint: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" placeholder="Reason for encounter..." />
              </div>
              <div className="flex justify-end gap-2 pt-2">
                <button type="button" onClick={() => setStartOpen(false)} className="px-4 py-2 rounded-lg border border-[#e5ebf2] font-semibold cursor-pointer">Cancel</button>
                <button type="submit" className="px-4 py-2 rounded-lg bg-[#2563eb] text-white font-semibold cursor-pointer">Create Encounter</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {vitalsEncounter && (
        <div className="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl w-full max-w-md shadow-xl border border-[#e5ebf2] overflow-hidden">
            <div className="px-5 py-4 border-b border-[#e5ebf2] flex items-center justify-between">
              <h3 className="text-base font-bold text-[#17253b]">Record Vitals — {vitalsEncounter.patientName}</h3>
              <button type="button" onClick={() => setVitalsEncounter(null)} className="p-1 text-slate-400 cursor-pointer"><X className="w-5 h-5" /></button>
            </div>
            <form onSubmit={handleSaveVitals} className="p-5 grid grid-cols-2 gap-3 text-xs">
              <div>
                <label className="block font-semibold mb-1">Blood Pressure *</label>
                <input required value={vitalsForm.bloodPressure} onChange={(e) => setVitalsForm({ ...vitalsForm, bloodPressure: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Heart Rate (bpm) *</label>
                <input required type="number" value={vitalsForm.heartRate} onChange={(e) => setVitalsForm({ ...vitalsForm, heartRate: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Temperature (°F) *</label>
                <input required type="number" step="0.1" value={vitalsForm.temperatureF} onChange={(e) => setVitalsForm({ ...vitalsForm, temperatureF: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Resp Rate (/min) *</label>
                <input required type="number" value={vitalsForm.respiratoryRate} onChange={(e) => setVitalsForm({ ...vitalsForm, respiratoryRate: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">SpO2 (%) *</label>
                <input required type="number" value={vitalsForm.spo2Percent} onChange={(e) => setVitalsForm({ ...vitalsForm, spo2Percent: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Weight (kg)</label>
                <input type="number" step="0.1" value={vitalsForm.weightKg} onChange={(e) => setVitalsForm({ ...vitalsForm, weightKg: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div className="col-span-2 flex justify-end gap-2 pt-2">
                <button type="button" onClick={() => setVitalsEncounter(null)} className="px-4 py-2 rounded-lg border border-[#e5ebf2] font-semibold cursor-pointer">Cancel</button>
                <button type="submit" className="px-4 py-2 rounded-lg bg-[#2563eb] text-white font-semibold cursor-pointer">Save Vitals</button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
