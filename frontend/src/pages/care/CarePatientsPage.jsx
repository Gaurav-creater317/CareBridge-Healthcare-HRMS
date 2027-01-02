import { useCallback, useEffect, useState } from 'react';
import { Link2, Plus, Search, Users, X } from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import identityService from '../../services/identityService';
import patientService from '../../services/patientService';
import { getApiErrorMessage } from '../../services/api';
import useDebounce from '../../hooks/useDebounce';
import useToast from '../../hooks/useToast';
import { formatDate } from '../../utils/dateUtils';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';
import Pagination from '../../components/common/Pagination';

const INITIAL_PATIENT = {
  firstName: '',
  lastName: '',
  dateOfBirth: '',
  gender: 'Female',
  phoneNumber: '',
  email: '',
  address: '',
  city: '',
  state: '',
  postalCode: '',
  bloodGroup: '',
  emergencyContactName: '',
  emergencyContactNumber: '',
  status: 'Active',
};

export default function CarePatientsPage() {
  const { user } = useAuth();
  const { showSuccess, showError } = useToast();
  const canEditPatients = ['Admin', 'FrontDesk'].includes(user?.role);

  const [data, setData] = useState({ items: [], totalCount: 0, page: 1, pageSize: 10, totalPages: 1 });
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const debouncedSearch = useDebounce(search, 300);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [modalOpen, setModalOpen] = useState(false);
  const [formValues, setFormValues] = useState(INITIAL_PATIENT);
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState('');

  const [linkModalPatient, setLinkModalPatient] = useState(null);
  const [linkUserId, setLinkUserId] = useState('');
  const [patientUsers, setPatientUsers] = useState([]);
  const [loadingPatientUsers, setLoadingPatientUsers] = useState(false);
  const [linkSubmitting, setLinkSubmitting] = useState(false);
  const [linkError, setLinkError] = useState('');

  const fetchPatientPortalUsers = useCallback(async () => {
    if (user?.role !== 'Admin') return;
    setLoadingPatientUsers(true);
    try {
      const res = await identityService.getUsers({ page: 1, pageSize: 50, role: 'Patient', isActive: true });
      setPatientUsers(res?.items || []);
    } catch {
      setPatientUsers([]);
    } finally {
      setLoadingPatientUsers(false);
    }
  }, [user?.role]);

  const fetchPatients = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await patientService.getPatients({
        page,
        pageSize: 10,
        search: debouncedSearch,
        status: statusFilter,
      });
      setData(res);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load patients.'));
    } finally {
      setLoading(false);
    }
  }, [page, debouncedSearch, statusFilter]);

  useEffect(() => {
    fetchPatients();
  }, [fetchPatients]);

  useEffect(() => {
    fetchPatientPortalUsers();
  }, [fetchPatientPortalUsers]);

  const handleCreate = async (e) => {
    e.preventDefault();
    setFormError('');
    setSaving(true);
    try {
      await patientService.createPatient(formValues);
      showSuccess('Patient created in PatientService.');
      setModalOpen(false);
      setFormValues(INITIAL_PATIENT);
      fetchPatients();
    } catch (err) {
      setFormError(getApiErrorMessage(err, 'Failed to register patient.'));
    } finally {
      setSaving(false);
    }
  };

  const handleStatusChange = async (patientId, nextStatus) => {
    try {
      await patientService.updatePatientStatus(patientId, nextStatus);
      showSuccess(`Patient status updated to ${nextStatus}.`);
      fetchPatients();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to update patient status.'));
    }
  };

  const handleLinkUser = async (e) => {
    e.preventDefault();
    if (!linkModalPatient) return;
    setLinkError('');
    setLinkSubmitting(true);
    try {
      const numericId = linkUserId === '' ? null : Number(linkUserId);
      await patientService.linkUser(linkModalPatient.id, numericId);
      showSuccess(numericId ? 'Patient portal account linked.' : 'Patient portal account unlinked.');
      setLinkModalPatient(null);
      setLinkUserId('');
      fetchPatients();
    } catch (err) {
      const message = getApiErrorMessage(err, 'Failed to bind portal user.');
      setLinkError(message);
      showError(message);
    } finally {
      setLinkSubmitting(false);
    }
  };

  return (
    <div className="space-y-5">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-[#17253b]">Patients</h1>
          <p className="text-sm text-[#718096]">Manage demographics, care status, and portal user links via PatientService.</p>
        </div>
        {canEditPatients && (
          <button
            type="button"
            onClick={() => {
              setFormError('');
              setModalOpen(true);
            }}
            className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-[#2563eb] text-white text-sm font-semibold hover:brightness-95 cursor-pointer self-start sm:self-auto"
          >
            <Plus className="w-4 h-4" />
            Add Patient
          </button>
        )}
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
              placeholder="Search name, Patient ID, phone, or email..."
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
            <option value="Active">Active</option>
            <option value="FollowUp">Follow-up</option>
            <option value="Inactive">Inactive</option>
          </select>
        </div>

        {loading ? (
          <div className="p-8"><LoadingSpinner label="Loading patients..." /></div>
        ) : error ? (
          <div className="p-6"><ErrorState title="Patients Error" message={error} onRetry={fetchPatients} /></div>
        ) : data.items.length === 0 ? (
          <div className="p-8"><EmptyState icon={Users} title="No matching patients" description="Adjust filters or register a new patient." /></div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-[#f9fbfd] text-[10px] uppercase tracking-wider text-[#8491a3] border-b border-[#e5ebf2]">
                    <th className="py-3 px-4">Patient</th>
                    <th className="py-3 px-4">Patient ID</th>
                    <th className="py-3 px-4">Date of Birth</th>
                    <th className="py-3 px-4">Insurance</th>
                    <th className="py-3 px-4">Status</th>
                    <th className="py-3 px-4 text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#f0f3f7]">
                  {data.items.map((p) => (
                    <tr key={p.id} className="hover:bg-slate-50/70">
                      <td className="py-3 px-4">
                        <p className="font-semibold text-[#17253b]">{p.fullName}</p>
                        <p className="text-[11px] text-[#718096]">{p.phoneNumber} · {p.email}</p>
                      </td>
                      <td className="py-3 px-4 font-mono">{p.patientCode}</td>
                      <td className="py-3 px-4">{formatDate(p.dateOfBirth)} ({p.age}y)</td>
                      <td className="py-3 px-4">{p.primaryInsuranceProvider || 'Self-pay'}</td>
                      <td className="py-3 px-4">
                        {canEditPatients ? (
                          <select
                            value={p.status}
                            onChange={(e) => handleStatusChange(p.id, e.target.value)}
                            className="px-2 py-1 rounded border border-[#e5ebf2] bg-white text-xs font-semibold"
                          >
                            <option value="Active">Active</option>
                            <option value="FollowUp">FollowUp</option>
                            <option value="Inactive">Inactive</option>
                          </select>
                        ) : (
                          <span className="px-2.5 py-0.5 rounded-full bg-[#e8f7f0] text-[#137a52] font-semibold">
                            {p.status}
                          </span>
                        )}
                      </td>
                      <td className="py-3 px-4 text-right">
                        {user?.role === 'Admin' && (() => {
                          const linkedAccount = p.userId
                            ? patientUsers.find((u) => u.id === p.userId)
                            : null;
                          return (
                            <button
                              type="button"
                              onClick={() => {
                                setLinkError('');
                                setLinkModalPatient(p);
                                setLinkUserId(p.userId ? String(p.userId) : '');
                                fetchPatientPortalUsers();
                              }}
                              className={`inline-flex items-center gap-1 px-2.5 py-1 rounded border text-xs font-semibold cursor-pointer ${
                                p.userId
                                  ? 'border-emerald-200 bg-emerald-50 text-emerald-700 hover:bg-emerald-100'
                                  : 'border-[#e5ebf2] text-[#34445c] hover:bg-slate-100'
                              }`}
                            >
                              <Link2 className="w-3 h-3" />
                              {p.userId
                                ? (linkedAccount ? `Linked: ${linkedAccount.username}` : `Linked (#${p.userId})`)
                                : 'Link Portal User'}
                            </button>
                          );
                        })()}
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
          <div className="bg-white rounded-2xl w-full max-w-2xl shadow-xl border border-[#e5ebf2] overflow-hidden max-h-[90vh] overflow-y-auto">
            <div className="px-5 py-4 border-b border-[#e5ebf2] flex items-center justify-between">
              <h3 className="text-base font-bold text-[#17253b]">Register New Patient</h3>
              <button type="button" onClick={() => setModalOpen(false)} className="p-1 text-slate-400 cursor-pointer">
                <X className="w-5 h-5" />
              </button>
            </div>
            <form onSubmit={handleCreate} className="p-5 grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
              {formError && <div className="sm:col-span-2 p-3 bg-red-50 border border-red-200 text-red-700 rounded-lg">{formError}</div>}
              <div>
                <label className="block font-semibold mb-1">First Name *</label>
                <input required value={formValues.firstName} onChange={(e) => setFormValues({ ...formValues, firstName: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Last Name *</label>
                <input required value={formValues.lastName} onChange={(e) => setFormValues({ ...formValues, lastName: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Date of Birth *</label>
                <input required type="date" value={formValues.dateOfBirth} onChange={(e) => setFormValues({ ...formValues, dateOfBirth: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Gender *</label>
                <select value={formValues.gender} onChange={(e) => setFormValues({ ...formValues, gender: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white">
                  <option value="Female">Female</option>
                  <option value="Male">Male</option>
                  <option value="Other">Other</option>
                </select>
              </div>
              <div>
                <label className="block font-semibold mb-1">Phone Number *</label>
                <input required value={formValues.phoneNumber} onChange={(e) => setFormValues({ ...formValues, phoneNumber: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Email *</label>
                <input required type="email" value={formValues.email} onChange={(e) => setFormValues({ ...formValues, email: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div className="sm:col-span-2">
                <label className="block font-semibold mb-1">Address *</label>
                <input required value={formValues.address} onChange={(e) => setFormValues({ ...formValues, address: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">City *</label>
                <input required value={formValues.city} onChange={(e) => setFormValues({ ...formValues, city: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">State *</label>
                <input required value={formValues.state} onChange={(e) => setFormValues({ ...formValues, state: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Postal Code *</label>
                <input required value={formValues.postalCode} onChange={(e) => setFormValues({ ...formValues, postalCode: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Blood Group</label>
                <input placeholder="e.g. O+" value={formValues.bloodGroup} onChange={(e) => setFormValues({ ...formValues, bloodGroup: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Emergency Contact Name *</label>
                <input required value={formValues.emergencyContactName} onChange={(e) => setFormValues({ ...formValues, emergencyContactName: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Emergency Phone *</label>
                <input required value={formValues.emergencyContactNumber} onChange={(e) => setFormValues({ ...formValues, emergencyContactNumber: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div className="sm:col-span-2 flex justify-end gap-2 pt-2">
                <button type="button" onClick={() => setModalOpen(false)} className="px-4 py-2 rounded-lg border border-[#e5ebf2] font-semibold cursor-pointer">Cancel</button>
                <button type="submit" disabled={saving} className="px-4 py-2 rounded-lg bg-[#2563eb] text-white font-semibold cursor-pointer">
                  {saving ? 'Saving...' : 'Save Patient'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {linkModalPatient && (
        <div className="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl w-full max-w-md shadow-xl border border-[#e5ebf2] p-5 space-y-4">
            <div className="flex items-center justify-between">
              <h3 className="text-base font-bold text-[#17253b]">Link Patient Portal Account</h3>
              <button
                type="button"
                onClick={() => setLinkModalPatient(null)}
                className="p-1 text-slate-400 hover:text-slate-600 cursor-pointer"
              >
                <X className="w-4 h-4" />
              </button>
            </div>
            <p className="text-xs text-[#718096]">
              Select an active <strong>Patient</strong> user account for <strong>{linkModalPatient.fullName}</strong> ({linkModalPatient.patientCode}).
            </p>
            <form onSubmit={handleLinkUser} className="space-y-3">
              {linkError && (
                <div className="p-2.5 bg-red-50 border border-red-200 text-red-700 rounded-lg text-xs">
                  {linkError}
                </div>
              )}
              <div>
                <label className="block text-xs font-semibold text-[#34445c] mb-1">Portal User Account</label>
                <select
                  value={linkUserId}
                  onChange={(e) => setLinkUserId(e.target.value)}
                  disabled={loadingPatientUsers || linkSubmitting}
                  className="w-full px-3 py-2 text-sm border border-[#e5ebf2] rounded-lg bg-white"
                >
                  <option value="">-- Unlinked (No Portal Access) --</option>
                  {patientUsers.map((u) => (
                    <option key={u.id} value={String(u.id)}>
                      {u.fullName} ({u.username} · {u.email})
                    </option>
                  ))}
                </select>
                {loadingPatientUsers && (
                  <p className="text-[11px] text-[#8491a3] mt-1">Loading Patient-role accounts...</p>
                )}
              </div>
              <div className="flex justify-end gap-2 pt-1">
                <button
                  type="button"
                  onClick={() => setLinkModalPatient(null)}
                  className="px-3 py-1.5 rounded-lg border border-[#e5ebf2] text-xs font-semibold cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={loadingPatientUsers || linkSubmitting}
                  className="px-4 py-1.5 rounded-lg bg-[#2563eb] text-white text-xs font-semibold disabled:opacity-60 cursor-pointer"
                >
                  {linkSubmitting ? 'Saving...' : 'Save Binding'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
