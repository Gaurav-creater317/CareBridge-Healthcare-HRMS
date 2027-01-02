import { useCallback, useEffect, useState } from 'react';
import { CalendarClock, CheckCircle2, Plus, Search, X } from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import appointmentService from '../../services/appointmentService';
import patientService from '../../services/patientService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';
import { formatDate, getTodayIsoDate } from '../../utils/dateUtils';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';
import Pagination from '../../components/common/Pagination';

export default function AppointmentsPage() {
  const { user } = useAuth();
  const { showSuccess, showError } = useToast();
  const isDoctor = user?.role === 'Doctor';
  const canBook = ['Admin', 'FrontDesk', 'Doctor'].includes(user?.role);

  const [data, setData] = useState({ items: [], totalCount: 0, page: 1, pageSize: 15, totalPages: 1 });
  const [page, setPage] = useState(1);
  const [dateFilter, setDateFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [modalOpen, setModalOpen] = useState(false);
  const [patients, setPatients] = useState([]);
  const [providers, setProviders] = useState([]);
  const [slots, setSlots] = useState([]);
  const [form, setForm] = useState({
    patientId: '',
    doctorUserId: '',
    appointmentDate: getTodayIsoDate(),
    startTime: '09:00',
    durationMinutes: 30,
    visitType: 'Office visit',
    reason: '',
    notes: '',
  });
  const [saving, setSaving] = useState(false);

  const fetchAppointments = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await appointmentService.getAppointments({
        page,
        pageSize: 15,
        date: dateFilter,
        status: statusFilter,
        search,
      });
      setData(res);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load appointments.'));
    } finally {
      setLoading(false);
    }
  }, [page, dateFilter, statusFilter, search]);

  useEffect(() => {
    fetchAppointments();
  }, [fetchAppointments]);

  const openNewModal = async () => {
    setModalOpen(true);
    try {
      const [patRes, provRes] = await Promise.all([
        patientService.getPatients({ page: 1, pageSize: 50 }),
        appointmentService.getProviders(),
      ]);
      setPatients(patRes.items || []);
      setProviders(provRes || []);
      if (provRes?.length > 0) {
        const docId = isDoctor && user?.id ? user.id : provRes[0].id;
        setForm((prev) => ({
          ...prev,
          doctorUserId: String(docId),
          patientId: patRes.items?.[0]?.id ? String(patRes.items[0].id) : '',
        }));
      }
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to load booking options.'));
    }
  };

  useEffect(() => {
    if (modalOpen && form.doctorUserId && form.appointmentDate) {
      appointmentService
        .getSlots(Number(form.doctorUserId), form.appointmentDate)
        .then((res) => setSlots(res || []))
        .catch(() => setSlots([]));
    }
  }, [modalOpen, form.doctorUserId, form.appointmentDate]);

  const handleCreate = async (e) => {
    e.preventDefault();
    setSaving(true);
    try {
      const timeFormatted = form.startTime.length === 5 ? `${form.startTime}:00` : form.startTime;
      await appointmentService.createAppointment({
        patientId: Number(form.patientId),
        doctorUserId: Number(form.doctorUserId),
        appointmentDate: form.appointmentDate,
        startTime: timeFormatted,
        durationMinutes: Number(form.durationMinutes),
        visitType: form.visitType,
        reason: form.reason,
        notes: form.notes || null,
      });
      showSuccess('Appointment scheduled.');
      setModalOpen(false);
      fetchAppointments();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to schedule appointment.'));
    } finally {
      setSaving(false);
    }
  };

  const handleStatusChange = async (id, nextStatus) => {
    try {
      await appointmentService.updateStatus(id, nextStatus);
      showSuccess(`Appointment marked ${nextStatus}.`);
      fetchAppointments();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Status update failed.'));
    }
  };

  return (
    <div className="space-y-5">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-[#17253b]">Appointments</h1>
          <p className="text-sm text-[#718096]">Schedule visits, view doctor availability slots, and manage check-ins.</p>
        </div>
        {canBook && (
          <button
            type="button"
            onClick={openNewModal}
            className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-[#2563eb] text-white text-sm font-semibold hover:brightness-95 cursor-pointer self-start sm:self-auto"
          >
            <Plus className="w-4 h-4" />
            New Appointment
          </button>
        )}
      </div>

      <div className="bg-white border border-[#e5ebf2] rounded-xl shadow-xs overflow-hidden">
        <div className="p-4 border-b border-[#e5ebf2] flex flex-col md:flex-row gap-3">
          <div className="relative flex-1">
            <Search className="w-4 h-4 text-[#8491a3] absolute left-3 top-1/2 -translate-y-1/2" />
            <input
              type="text"
              value={search}
              onChange={(e) => {
                setSearch(e.target.value);
                setPage(1);
              }}
              placeholder="Search patient, doctor, code, or reason..."
              className="w-full pl-9 pr-3 py-2 text-sm border border-[#e5ebf2] rounded-lg"
            />
          </div>
          <input
            type="date"
            value={dateFilter}
            onChange={(e) => {
              setDateFilter(e.target.value);
              setPage(1);
            }}
            className="px-3 py-2 text-sm border border-[#e5ebf2] rounded-lg"
          />
          <select
            value={statusFilter}
            onChange={(e) => {
              setStatusFilter(e.target.value);
              setPage(1);
            }}
            className="px-3 py-2 text-sm border border-[#e5ebf2] rounded-lg bg-white"
          >
            <option value="">All Statuses</option>
            <option value="Scheduled">Scheduled</option>
            <option value="CheckedIn">Checked In</option>
            <option value="Completed">Completed</option>
            <option value="Cancelled">Cancelled</option>
            <option value="NoShow">No Show</option>
          </select>
        </div>

        {loading ? (
          <div className="p-8"><LoadingSpinner label="Loading appointments..." /></div>
        ) : error ? (
          <div className="p-6"><ErrorState title="Appointments Error" message={error} onRetry={fetchAppointments} /></div>
        ) : data.items.length === 0 ? (
          <div className="p-8"><EmptyState icon={CalendarClock} title="No appointments found" description="Schedule a new visit or adjust filters." /></div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-[#f9fbfd] text-[10px] uppercase tracking-wider text-[#8491a3] border-b border-[#e5ebf2]">
                    <th className="py-3 px-4">Code</th>
                    <th className="py-3 px-4">Patient</th>
                    <th className="py-3 px-4">Provider</th>
                    <th className="py-3 px-4">Date & Time</th>
                    <th className="py-3 px-4">Visit Type</th>
                    <th className="py-3 px-4">Status</th>
                    <th className="py-3 px-4 text-right">Workflow Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#f0f3f7]">
                  {data.items.map((a) => (
                    <tr key={a.id} className="hover:bg-slate-50/70">
                      <td className="py-3 px-4 font-mono font-semibold">{a.appointmentCode}</td>
                      <td className="py-3 px-4">
                        <p className="font-semibold text-[#17253b]">{a.patientName}</p>
                        <p className="text-[11px] text-[#718096]">{a.patientCode} · {a.reason}</p>
                      </td>
                      <td className="py-3 px-4">{a.doctorName}</td>
                      <td className="py-3 px-4">
                        {formatDate(a.appointmentDate)} · {a.startTime.slice(0, 5)}–{a.endTime.slice(0, 5)}
                      </td>
                      <td className="py-3 px-4">
                        <span className="px-2 py-0.5 rounded bg-[#f2f6fb] text-[#58708e] font-semibold">{a.visitType}</span>
                      </td>
                      <td className="py-3 px-4">
                        <span
                          className={`px-2.5 py-0.5 rounded-full font-semibold ${
                            a.status === 'Completed'
                              ? 'bg-[#e8f7f0] text-[#137a52]'
                              : a.status === 'CheckedIn'
                              ? 'bg-[#eaf1ff] text-[#2458bd]'
                              : a.status === 'Cancelled' || a.status === 'NoShow'
                              ? 'bg-[#fdecec] text-[#b33737]'
                              : 'bg-[#fff5df] text-[#9a650d]'
                          }`}
                        >
                          {a.status}
                        </span>
                      </td>
                      <td className="py-3 px-4 text-right">
                        <div className="flex items-center justify-end gap-1.5">
                          {a.status === 'Scheduled' && (
                            <>
                              <button
                                type="button"
                                onClick={() => handleStatusChange(a.id, 'CheckedIn')}
                                className="inline-flex items-center gap-1 px-2.5 py-1 rounded border border-blue-200 text-blue-700 hover:bg-blue-50 font-semibold cursor-pointer"
                              >
                                <CheckCircle2 className="w-3 h-3" />
                                Check In
                              </button>
                              <button
                                type="button"
                                onClick={() => handleStatusChange(a.id, 'Cancelled')}
                                className="px-2 py-1 rounded border border-red-200 text-red-700 hover:bg-red-50 font-semibold cursor-pointer"
                              >
                                Cancel
                              </button>
                            </>
                          )}
                          {a.status === 'CheckedIn' && (
                            <button
                              type="button"
                              onClick={() => handleStatusChange(a.id, 'Completed')}
                              className="px-2.5 py-1 rounded border border-emerald-200 text-emerald-700 hover:bg-emerald-50 font-semibold cursor-pointer"
                            >
                              Complete Visit
                            </button>
                          )}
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

      {modalOpen && (
        <div className="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl w-full max-w-lg shadow-xl border border-[#e5ebf2] overflow-hidden">
            <div className="px-5 py-4 border-b border-[#e5ebf2] flex items-center justify-between">
              <h3 className="text-base font-bold text-[#17253b]">Schedule Appointment</h3>
              <button type="button" onClick={() => setModalOpen(false)} className="p-1 text-slate-400 cursor-pointer">
                <X className="w-5 h-5" />
              </button>
            </div>
            <form onSubmit={handleCreate} className="p-5 space-y-3 text-xs">
              <div>
                <label className="block font-semibold mb-1">Patient *</label>
                <select required value={form.patientId} onChange={(e) => setForm({ ...form, patientId: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white">
                  <option value="">Select patient...</option>
                  {patients.map((p) => (
                    <option key={p.id} value={p.id}>{p.patientCode} — {p.fullName}</option>
                  ))}
                </select>
              </div>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold mb-1">Provider (Doctor) *</label>
                  <select
                    required
                    disabled={isDoctor}
                    value={form.doctorUserId}
                    onChange={(e) => setForm({ ...form, doctorUserId: e.target.value })}
                    className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white disabled:bg-slate-100 disabled:text-slate-600"
                  >
                    {providers.map((doc) => (
                      <option key={doc.id} value={doc.id}>{doc.fullName}</option>
                    ))}
                  </select>
                </div>
                <div>
                  <label className="block font-semibold mb-1">Date *</label>
                  <input required type="date" value={form.appointmentDate} onChange={(e) => setForm({ ...form, appointmentDate: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
                </div>
              </div>
              <div>
                <label className="block font-semibold mb-1">Available Slots</label>
                <div className="flex flex-wrap gap-1.5 max-h-24 overflow-y-auto p-2 border border-[#e5ebf2] rounded-lg bg-slate-50">
                  {slots.length === 0 ? (
                    <span className="text-[#718096]">No configured schedule slots for this day (enter manual time below).</span>
                  ) : (
                    slots.map((s) => (
                      <button
                        key={s.startTime}
                        type="button"
                        disabled={!s.isAvailable}
                        onClick={() => setForm({ ...form, startTime: s.startTime.slice(0, 5) })}
                        className={`px-2 py-1 rounded text-[11px] font-semibold border cursor-pointer ${
                          !s.isAvailable
                            ? 'bg-slate-200 text-slate-400 border-slate-200 cursor-not-allowed'
                            : form.startTime === s.startTime.slice(0, 5)
                            ? 'bg-[#2563eb] text-white border-[#2563eb]'
                            : 'bg-white text-[#17253b] border-[#e5ebf2] hover:border-blue-400'
                        }`}
                      >
                        {s.startTime.slice(0, 5)}
                      </button>
                    ))
                  )}
                </div>
              </div>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold mb-1">Start Time *</label>
                  <input required type="time" value={form.startTime} onChange={(e) => setForm({ ...form, startTime: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
                </div>
                <div>
                  <label className="block font-semibold mb-1">Visit Type *</label>
                  <select value={form.visitType} onChange={(e) => setForm({ ...form, visitType: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white">
                    <option>Office visit</option>
                    <option>Annual wellness</option>
                    <option>Follow-up</option>
                    <option>Acute visit</option>
                    <option>Telehealth</option>
                  </select>
                </div>
              </div>
              <div>
                <label className="block font-semibold mb-1">Reason for Visit *</label>
                <input required value={form.reason} onChange={(e) => setForm({ ...form, reason: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" placeholder="e.g. Follow-up blood pressure check" />
              </div>
              <div className="flex justify-end gap-2 pt-2">
                <button type="button" onClick={() => setModalOpen(false)} className="px-4 py-2 rounded-lg border border-[#e5ebf2] font-semibold cursor-pointer">Cancel</button>
                <button type="submit" disabled={saving} className="px-4 py-2 rounded-lg bg-[#2563eb] text-white font-semibold cursor-pointer">
                  {saving ? 'Scheduling...' : 'Save Appointment'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
