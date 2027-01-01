import { useCallback, useEffect, useState } from 'react';
import { CalendarClock, CreditCard, Lock, Pill, Plus, Save, Stethoscope, UserCheck, X } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useAuth } from '../../context/AuthContext';
import patientService from '../../services/patientService';
import appointmentService from '../../services/appointmentService';
import clinicalService from '../../services/clinicalService';
import billingService from '../../services/billingService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';
import { formatDate, formatDateTime, getTodayIsoDate } from '../../utils/dateUtils';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import ErrorState from '../../components/common/ErrorState';

export function PatientPortalDashboard() {
  const { user } = useAuth();
  const [profile, setProfile] = useState(null);
  const [appointments, setAppointments] = useState([]);
  const [summaries, setSummaries] = useState([]);
  const [prescriptions, setPrescriptions] = useState([]);
  const [statements, setStatements] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadPortal = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [prof, appts, sums, rxs, stmts] = await Promise.all([
        patientService.getMyProfile(),
        appointmentService.getMyAppointments({ page: 1, pageSize: 10 }),
        clinicalService.getMySignedSummaries(),
        clinicalService.getMyPrescriptions({ page: 1, pageSize: 10 }),
        billingService.getMyStatements({ page: 1, pageSize: 10 }),
      ]);
      setProfile(prof);
      setAppointments(appts.items || []);
      setSummaries(sums || []);
      setPrescriptions(rxs.items || []);
      setStatements(stmts.items || []);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Unable to load your Patient Portal overview.'));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadPortal();
  }, [loadPortal]);

  if (loading) return <LoadingSpinner label="Loading your health portal..." />;
  if (error) return <ErrorState title="Portal Error" message={error} onRetry={loadPortal} />;

  const openBalance = statements
    .filter((s) => s.status !== 'Denied')
    .reduce((sum, s) => sum + Number(s.balanceAmount || 0), 0);

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-[#17253b]">Welcome, {profile?.fullName || user?.fullName}</h1>
          <p className="text-sm text-[#718096]">
            Patient ID: <span className="font-mono font-semibold text-[#17253b]">{profile?.patientCode}</span> · All records scoped securely to your authenticated session.
          </p>
        </div>
        <Link to="/portal/appointments" className="px-4 py-2 rounded-lg bg-[#2563eb] text-white text-sm font-semibold self-start sm:self-auto">
          Book / View Appointments
        </Link>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
          <div className="flex justify-between text-xs text-[#718096]"><span>My Appointments</span><CalendarClock className="w-4 h-4 text-[#2563eb]" /></div>
          <p className="text-3xl font-bold mt-2">{appointments.length}</p>
          <p className="text-xs text-[#16845b] mt-1">Linked to PatientService</p>
        </div>
        <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
          <div className="flex justify-between text-xs text-[#718096]"><span>Signed Visit Summaries</span><Stethoscope className="w-4 h-4 text-[#2563eb]" /></div>
          <p className="text-3xl font-bold mt-2">{summaries.length}</p>
          <p className="text-xs text-[#16845b] mt-1">Read-only finalized notes</p>
        </div>
        <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
          <div className="flex justify-between text-xs text-[#718096]"><span>Active Prescriptions</span><Pill className="w-4 h-4 text-[#2563eb]" /></div>
          <p className="text-3xl font-bold mt-2">{prescriptions.filter((p) => p.status !== 'Cancelled').length}</p>
          <p className="text-xs text-[#718096] mt-1">{prescriptions.length} total on file</p>
        </div>
        <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
          <div className="flex justify-between text-xs text-[#718096]"><span>Open Balance</span><CreditCard className="w-4 h-4 text-[#2563eb]" /></div>
          <p className="text-3xl font-bold mt-2">${openBalance.toFixed(2)}</p>
          <p className="text-xs text-[#718096] mt-1">{statements.length} billing statements</p>
        </div>
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
          <div className="flex justify-between items-center mb-3">
            <h2 className="text-sm font-bold text-[#17253b]">Recent Signed Visit Summaries</h2>
            <Link to="/portal/visit-summaries" className="text-xs font-semibold text-[#2563eb]">View all →</Link>
          </div>
          {summaries.length === 0 ? (
            <p className="text-xs text-[#718096] py-4">No signed visit summaries available yet.</p>
          ) : (
            <div className="space-y-3">
              {summaries.slice(0, 3).map((s) => (
                <div key={s.encounterId} className="p-3 rounded-lg bg-[#f4f7fb] border border-[#e5ebf2] text-xs space-y-1">
                  <div className="flex justify-between font-semibold">
                    <span>{s.visitType} · {s.providerName}</span>
                    <span className="text-[#137a52]">{formatDate(s.visitDate)}</span>
                  </div>
                  <p className="text-[#34445c]"><strong>Assessment:</strong> {s.assessmentSummary}</p>
                  <p className="text-[#34445c]"><strong>Plan:</strong> {s.planInstructions}</p>
                </div>
              ))}
            </div>
          )}
        </div>

        <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
          <div className="flex justify-between items-center mb-3">
            <h2 className="text-sm font-bold text-[#17253b]">Upcoming Appointments</h2>
            <Link to="/portal/appointments" className="text-xs font-semibold text-[#2563eb]">Manage →</Link>
          </div>
          {appointments.length === 0 ? (
            <p className="text-xs text-[#718096] py-4">No appointments found.</p>
          ) : (
            <div className="divide-y divide-[#f0f3f7] text-xs">
              {appointments.slice(0, 4).map((a) => (
                <div key={a.id} className="py-2.5 flex justify-between items-center">
                  <div>
                    <p className="font-semibold text-[#17253b]">{a.doctorName} · {a.visitType}</p>
                    <p className="text-[#718096]">{formatDate(a.appointmentDate)} at {a.startTime.slice(0, 5)}</p>
                  </div>
                  <span className="px-2.5 py-0.5 rounded-full bg-[#eaf1ff] text-[#2458bd] font-semibold">{a.status}</span>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}

export function PatientProfilePage() {
  const { showSuccess, showError } = useToast();
  const [profile, setProfile] = useState(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);

  useEffect(() => {
    patientService
      .getMyProfile()
      .then(setProfile)
      .catch((err) => showError(getApiErrorMessage(err, 'Failed to load profile.')))
      .finally(() => setLoading(false));
  }, [showError]);

  const handleSave = async (e) => {
    e.preventDefault();
    if (!profile) return;
    setSaving(true);
    try {
      const updated = await patientService.updateMyProfile({
        phoneNumber: profile.phoneNumber,
        email: profile.email,
        address: profile.address,
        city: profile.city,
        state: profile.state,
        postalCode: profile.postalCode,
        emergencyContactName: profile.emergencyContactName,
        emergencyContactNumber: profile.emergencyContactNumber,
      });
      setProfile(updated);
      showSuccess('Your contact details were updated.');
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to update profile.'));
    } finally {
      setSaving(false);
    }
  };

  if (loading) return <LoadingSpinner label="Loading your profile..." />;
  if (!profile) return <ErrorState title="Profile Unavailable" message="No patient record is linked to your account." />;

  return (
    <div className="space-y-5">
      <div className="flex items-center gap-3">
        <UserCheck className="w-6 h-6 text-[#2563eb]" />
        <div>
          <h1 className="text-2xl font-bold text-[#17253b]">{profile.fullName}</h1>
          <p className="text-xs text-[#718096]">Patient ID: {profile.patientCode} · DOB: {formatDate(profile.dateOfBirth)} ({profile.age}y) · Blood Group: {profile.bloodGroup || 'Not listed'}</p>
        </div>
      </div>

      <form onSubmit={handleSave} className="bg-white border border-[#e5ebf2] rounded-xl p-6 shadow-xs grid grid-cols-1 sm:grid-cols-2 gap-4 text-xs">
        <div>
          <label className="block font-semibold mb-1">Phone Number *</label>
          <input required value={profile.phoneNumber} onChange={(e) => setProfile({ ...profile, phoneNumber: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
        </div>
        <div>
          <label className="block font-semibold mb-1">Email *</label>
          <input required type="email" value={profile.email} onChange={(e) => setProfile({ ...profile, email: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
        </div>
        <div className="sm:col-span-2">
          <label className="block font-semibold mb-1">Address *</label>
          <input required value={profile.address} onChange={(e) => setProfile({ ...profile, address: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
        </div>
        <div>
          <label className="block font-semibold mb-1">City *</label>
          <input required value={profile.city} onChange={(e) => setProfile({ ...profile, city: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
        </div>
        <div>
          <label className="block font-semibold mb-1">State *</label>
          <input required value={profile.state} onChange={(e) => setProfile({ ...profile, state: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
        </div>
        <div>
          <label className="block font-semibold mb-1">Postal Code *</label>
          <input required value={profile.postalCode} onChange={(e) => setProfile({ ...profile, postalCode: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
        </div>
        <div>
          <label className="block font-semibold mb-1">Emergency Contact Name *</label>
          <input required value={profile.emergencyContactName} onChange={(e) => setProfile({ ...profile, emergencyContactName: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
        </div>
        <div>
          <label className="block font-semibold mb-1">Emergency Contact Phone *</label>
          <input required value={profile.emergencyContactNumber} onChange={(e) => setProfile({ ...profile, emergencyContactNumber: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
        </div>
        <div className="sm:col-span-2 flex justify-end">
          <button type="submit" disabled={saving} className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-[#2563eb] text-white font-semibold cursor-pointer">
            <Save className="w-4 h-4" />
            {saving ? 'Saving...' : 'Update Contact Details'}
          </button>
        </div>
      </form>
    </div>
  );
}

export function PatientAppointmentsPage() {
  const { showSuccess, showError } = useToast();
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);
  const [bookOpen, setBookOpen] = useState(false);
  const [providers, setProviders] = useState([]);
  const [form, setForm] = useState({ doctorUserId: '', appointmentDate: getTodayIsoDate(), startTime: '15:00', visitType: 'Follow-up', reason: '' });

  const load = useCallback(async () => {
    setLoading(true);
    try {
      const res = await appointmentService.getMyAppointments({ page: 1, pageSize: 30 });
      setItems(res.items || []);
    } catch (err) {
      showError(getApiErrorMessage(err, 'Unable to load appointments.'));
    } finally {
      setLoading(false);
    }
  }, [showError]);

  useEffect(() => {
    load();
  }, [load]);

  const openBook = async () => {
    setBookOpen(true);
    try {
      const docs = await appointmentService.getProviders();
      setProviders(docs || []);
      if (docs?.[0]?.id) setForm((prev) => ({ ...prev, doctorUserId: String(docs[0].id) }));
    } catch (err) {
      showError(getApiErrorMessage(err, 'Unable to load providers.'));
    }
  };

  const handleBook = async (e) => {
    e.preventDefault();
    try {
      await appointmentService.createAppointment({
        doctorUserId: Number(form.doctorUserId),
        appointmentDate: form.appointmentDate,
        startTime: form.startTime.length === 5 ? `${form.startTime}:00` : form.startTime,
        durationMinutes: 30,
        visitType: form.visitType,
        reason: form.reason,
      });
      showSuccess('Appointment booked.');
      setBookOpen(false);
      load();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Booking failed.'));
    }
  };

  const handleCancel = async (id) => {
    try {
      await appointmentService.updateStatus(id, 'Cancelled', 'Cancelled by patient via Patient Portal');
      showSuccess('Appointment cancelled.');
      load();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Cancellation failed.'));
    }
  };

  if (loading) return <LoadingSpinner label="Loading your appointments..." />;

  return (
    <div className="space-y-5">
      <div className="flex items-center justify-between">
        <div>
          <h1 className="text-2xl font-bold text-[#17253b]">My Appointments</h1>
          <p className="text-sm text-[#718096]">Schedule a visit or manage upcoming appointments.</p>
        </div>
        <button type="button" onClick={openBook} className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-[#2563eb] text-white text-sm font-semibold cursor-pointer">
          <Plus className="w-4 h-4" />Book Appointment
        </button>
      </div>

      <div className="bg-white border border-[#e5ebf2] rounded-xl overflow-hidden shadow-xs">
        <table className="w-full text-left border-collapse text-xs">
          <thead>
            <tr className="bg-[#f9fbfd] text-[10px] uppercase tracking-wider text-[#8491a3] border-b border-[#e5ebf2]">
              <th className="py-3 px-4">Code</th>
              <th className="py-3 px-4">Doctor</th>
              <th className="py-3 px-4">Date &amp; Time</th>
              <th className="py-3 px-4">Visit Type &amp; Reason</th>
              <th className="py-3 px-4">Status</th>
              <th className="py-3 px-4 text-right">Action</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-[#f0f3f7]">
            {items.map((a) => (
              <tr key={a.id}>
                <td className="py-3 px-4 font-mono font-semibold">{a.appointmentCode}</td>
                <td className="py-3 px-4">{a.doctorName}</td>
                <td className="py-3 px-4">{formatDate(a.appointmentDate)} · {a.startTime.slice(0, 5)}</td>
                <td className="py-3 px-4"><p className="font-semibold">{a.visitType}</p><p className="text-[#718096]">{a.reason}</p></td>
                <td className="py-3 px-4"><span className="px-2.5 py-0.5 rounded-full bg-[#eaf1ff] text-[#2458bd] font-semibold">{a.status}</span></td>
                <td className="py-3 px-4 text-right">
                  {a.status === 'Scheduled' && (
                    <button type="button" onClick={() => handleCancel(a.id)} className="px-2.5 py-1 rounded border border-red-200 text-red-700 font-semibold cursor-pointer">
                      Cancel
                    </button>
                  )}
                </td>
              </tr>
            ))}
            {items.length === 0 && <tr><td colSpan={6} className="py-6 text-center text-[#718096]">No appointments scheduled.</td></tr>}
          </tbody>
        </table>
      </div>

      {bookOpen && (
        <div className="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl w-full max-w-md shadow-xl border border-[#e5ebf2] overflow-hidden">
            <div className="px-5 py-4 border-b border-[#e5ebf2] flex justify-between items-center">
              <h3 className="text-base font-bold text-[#17253b]">Book Appointment</h3>
              <button type="button" onClick={() => setBookOpen(false)} className="p-1 text-slate-400 cursor-pointer"><X className="w-5 h-5" /></button>
            </div>
            <form onSubmit={handleBook} className="p-5 space-y-3 text-xs">
              <div>
                <label className="block font-semibold mb-1">Provider *</label>
                <select required value={form.doctorUserId} onChange={(e) => setForm({ ...form, doctorUserId: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white">
                  {providers.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}
                </select>
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold mb-1">Date *</label>
                  <input required type="date" value={form.appointmentDate} onChange={(e) => setForm({ ...form, appointmentDate: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
                </div>
                <div>
                  <label className="block font-semibold mb-1">Time *</label>
                  <input required type="time" value={form.startTime} onChange={(e) => setForm({ ...form, startTime: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
                </div>
              </div>
              <div>
                <label className="block font-semibold mb-1">Visit Type *</label>
                <select value={form.visitType} onChange={(e) => setForm({ ...form, visitType: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white">
                  <option>Office visit</option>
                  <option>Follow-up</option>
                  <option>Annual wellness</option>
                  <option>Telehealth</option>
                </select>
              </div>
              <div>
                <label className="block font-semibold mb-1">Reason *</label>
                <input required value={form.reason} onChange={(e) => setForm({ ...form, reason: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" placeholder="Reason for your visit" />
              </div>
              <div className="flex justify-end gap-2 pt-2">
                <button type="button" onClick={() => setBookOpen(false)} className="px-4 py-2 rounded-lg border border-[#e5ebf2] font-semibold cursor-pointer">Cancel</button>
                <button type="submit" className="px-4 py-2 rounded-lg bg-[#2563eb] text-white font-semibold cursor-pointer">Confirm Booking</button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

export function PatientVisitSummariesPage() {
  const [summaries, setSummaries] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    clinicalService
      .getMySignedSummaries()
      .then(setSummaries)
      .catch((err) => setError(getApiErrorMessage(err, 'Unable to load visit summaries.')))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner label="Loading signed visit summaries..." />;
  if (error) return <ErrorState title="Visit Summaries Error" message={error} />;

  return (
    <div className="space-y-5">
      <div>
        <h1 className="text-2xl font-bold text-[#17253b]">Signed Visit Summaries</h1>
        <p className="text-sm text-[#718096]">
          Read-only clinical after-visit summaries finalized and electronically signed by your physician. Draft clinical notes remain private to your care team.
        </p>
      </div>

      {summaries.length === 0 ? (
        <div className="bg-white border border-[#e5ebf2] rounded-xl p-8 text-center text-sm text-[#718096]">
          No signed visit summaries available yet.
        </div>
      ) : (
        <div className="space-y-4">
          {summaries.map((s) => (
            <div key={s.encounterId} className="bg-white border border-[#e5ebf2] rounded-xl p-6 shadow-xs space-y-4">
              <div className="flex flex-wrap items-center justify-between gap-2 pb-3 border-b border-[#e5ebf2]">
                <div>
                  <h2 className="text-base font-bold text-[#17253b]">{s.visitType} ({s.encounterCode})</h2>
                  <p className="text-xs text-[#718096]">Visit Date: {formatDate(s.visitDate)} · Signed by {s.signedByName} on {formatDateTime(s.signedAtUtc)}</p>
                </div>
                <span className="inline-flex items-center gap-1 px-2.5 py-1 rounded-full bg-[#e8f7f0] text-[#137a52] text-xs font-bold">
                  <Lock className="w-3.5 h-3.5" />Signed &amp; Verified (Read-Only)
                </span>
              </div>

              {s.vitalsSummary && (
                <div className="grid grid-cols-2 sm:grid-cols-4 gap-3 p-3 rounded-lg bg-[#f4f7fb] text-xs">
                  <div><span className="text-[#718096] block">Blood Pressure</span><strong>{s.vitalsSummary.bloodPressure} mmHg</strong></div>
                  <div><span className="text-[#718096] block">Heart Rate</span><strong>{s.vitalsSummary.heartRate} bpm</strong></div>
                  <div><span className="text-[#718096] block">Temperature</span><strong>{s.vitalsSummary.temperatureF} °F</strong></div>
                  <div><span className="text-[#718096] block">SpO2</span><strong>{s.vitalsSummary.spo2Percent}%</strong></div>
                </div>
              )}

              <div className="grid grid-cols-1 md:grid-cols-2 gap-4 text-xs">
                <div className="p-3 rounded-lg border border-[#e5ebf2]">
                  <p className="font-bold text-[#17253b] mb-1">Clinical Assessment</p>
                  <p className="text-[#34445c] whitespace-pre-line">{s.assessmentSummary}</p>
                </div>
                <div className="p-3 rounded-lg border border-[#e5ebf2]">
                  <p className="font-bold text-[#17253b] mb-1">Care Plan &amp; Instructions</p>
                  <p className="text-[#34445c] whitespace-pre-line">{s.planInstructions}</p>
                  {s.followUpTimeframe && <p className="text-[#2563eb] font-semibold mt-2">Follow-up: {s.followUpTimeframe}</p>}
                </div>
              </div>

              {s.amendments?.length > 0 && (
                <div className="p-3 rounded-lg bg-slate-50 border border-[#e5ebf2] text-xs space-y-1">
                  <p className="font-bold text-[#17253b]">Signed Amendments</p>
                  {s.amendments.map((am) => (
                    <p key={am.id} className="text-[#34445c]">• <strong>{am.reason}:</strong> {am.amendmentText} ({am.amendedByName})</p>
                  ))}
                </div>
              )}
            </div>
          ))}
        </div>
      )}
    </div>
  );
}

export function PatientPrescriptionsPage() {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    clinicalService
      .getMyPrescriptions({ page: 1, pageSize: 30 })
      .then((res) => setItems(res.items || []))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner label="Loading your prescriptions..." />;

  return (
    <div className="space-y-5">
      <div>
        <h1 className="text-2xl font-bold text-[#17253b]">My Prescriptions</h1>
        <p className="text-sm text-[#718096]">Medications prescribed to your CareBridge patient profile.</p>
      </div>
      <div className="bg-white border border-[#e5ebf2] rounded-xl overflow-hidden shadow-xs">
        <table className="w-full text-left border-collapse text-xs">
          <thead>
            <tr className="bg-[#f9fbfd] text-[10px] uppercase tracking-wider text-[#8491a3] border-b border-[#e5ebf2]">
              <th className="py-3 px-4">Rx Code</th>
              <th className="py-3 px-4">Medication</th>
              <th className="py-3 px-4">Directions</th>
              <th className="py-3 px-4">Pharmacy</th>
              <th className="py-3 px-4">Doctor</th>
              <th className="py-3 px-4">Status</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-[#f0f3f7]">
            {items.map((rx) => (
              <tr key={rx.id}>
                <td className="py-3 px-4 font-mono font-semibold">{rx.prescriptionCode}</td>
                <td className="py-3 px-4 font-semibold">{rx.medicationName} ({rx.dosage})</td>
                <td className="py-3 px-4">{rx.directions} · {rx.frequency} ({rx.duration})</td>
                <td className="py-3 px-4">{rx.pharmacyName}</td>
                <td className="py-3 px-4">{rx.prescribedByName}</td>
                <td className="py-3 px-4"><span className="px-2.5 py-0.5 rounded-full bg-[#e8f7f0] text-[#137a52] font-semibold">{rx.status}</span></td>
              </tr>
            ))}
            {items.length === 0 && <tr><td colSpan={6} className="py-6 text-center text-[#718096]">No prescriptions on file.</td></tr>}
          </tbody>
        </table>
      </div>
    </div>
  );
}

export function PatientStatementsPage() {
  const [items, setItems] = useState([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    billingService
      .getMyStatements({ page: 1, pageSize: 30 })
      .then((res) => setItems(res.items || []))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner label="Loading your billing statements..." />;

  return (
    <div className="space-y-5">
      <div>
        <h1 className="text-2xl font-bold text-[#17253b]">Billing Statements</h1>
        <p className="text-sm text-[#718096]">Insurance claims and payment history for your visits.</p>
      </div>
      <div className="bg-white border border-[#e5ebf2] rounded-xl overflow-hidden shadow-xs">
        <table className="w-full text-left border-collapse text-xs">
          <thead>
            <tr className="bg-[#f9fbfd] text-[10px] uppercase tracking-wider text-[#8491a3] border-b border-[#e5ebf2]">
              <th className="py-3 px-4">Claim #</th>
              <th className="py-3 px-4">Service Date</th>
              <th className="py-3 px-4">Payer</th>
              <th className="py-3 px-4">Billed</th>
              <th className="py-3 px-4">Paid</th>
              <th className="py-3 px-4">Balance</th>
              <th className="py-3 px-4">Status</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-[#f0f3f7]">
            {items.map((c) => (
              <tr key={c.id}>
                <td className="py-3 px-4 font-mono font-semibold">{c.claimNumber}</td>
                <td className="py-3 px-4">{formatDate(c.serviceDate)}</td>
                <td className="py-3 px-4">{c.payerName}</td>
                <td className="py-3 px-4">${c.billedAmount.toFixed(2)}</td>
                <td className="py-3 px-4 text-[#16845b] font-semibold">${c.paidAmount.toFixed(2)}</td>
                <td className="py-3 px-4 font-bold">${c.balanceAmount.toFixed(2)}</td>
                <td className="py-3 px-4"><span className="px-2.5 py-0.5 rounded-full bg-[#eaf1ff] text-[#2458bd] font-semibold">{c.status}</span></td>
              </tr>
            ))}
            {items.length === 0 && <tr><td colSpan={7} className="py-6 text-center text-[#718096]">No billing statements found.</td></tr>}
          </tbody>
        </table>
      </div>
    </div>
  );
}
