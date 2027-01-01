import { useCallback, useEffect, useState } from 'react';
import {
  History,
  KeyRound,
  Loader2,
  Plus,
  Search,
  Shield,
  UserCheck,
  UserCog,
  Users,
  UserX,
  X,
} from 'lucide-react';
import identityService from '../../services/identityService';
import { getApiErrorMessage } from '../../services/api';
import useDebounce from '../../hooks/useDebounce';
import useToast from '../../hooks/useToast';
import { formatDateTime } from '../../utils/dateUtils';
import StatCard from '../../components/common/StatCard';
import Pagination from '../../components/common/Pagination';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';

const ROLE_BADGE_MAP = {
  Admin: 'bg-teal-50 text-teal-700 border-teal-200',
  Doctor: 'bg-blue-50 text-blue-700 border-blue-200',
  Nurse: 'bg-emerald-50 text-emerald-700 border-emerald-200',
  FrontDesk: 'bg-sky-50 text-sky-700 border-sky-200',
  BillingStaff: 'bg-amber-50 text-amber-800 border-amber-200',
  Patient: 'bg-slate-100 text-slate-700 border-slate-200',
};

const AUDIT_ACTIONS = [
  'LoginSuccess',
  'LoginFailed',
  'UserCreated',
  'UserUpdated',
  'UserRoleAssigned',
  'UserStatusChanged',
  'UserPasswordReset',
  'PracticeSettingsUpdated',
];

export default function UserManagement() {
  const { showSuccess, showError } = useToast();
  const [activeTab, setActiveTab] = useState('users');

  const [usersData, setUsersData] = useState({ items: [], totalCount: 0, page: 1, pageSize: 10, totalPages: 1 });
  const [roles, setRoles] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [page, setPage] = useState(1);
  const [searchInput, setSearchInput] = useState('');
  const [roleFilter, setRoleFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const debouncedSearch = useDebounce(searchInput, 350);

  const [logsData, setLogsData] = useState({ items: [], totalCount: 0, page: 1, pageSize: 15, totalPages: 1 });
  const [logsLoading, setLogsLoading] = useState(false);
  const [logsPage, setLogsPage] = useState(1);
  const [logActionFilter, setLogActionFilter] = useState('');
  const [logSearch, setLogSearch] = useState('');
  const debouncedLogSearch = useDebounce(logSearch, 350);

  const [formOpen, setFormOpen] = useState(false);
  const [editingUser, setEditingUser] = useState(null);
  const [formValues, setFormValues] = useState({
    fullName: '',
    username: '',
    email: '',
    password: '',
    role: 'Doctor',
    isActive: true,
  });
  const [submitting, setSubmitting] = useState(false);
  const [formError, setFormError] = useState('');

  const [resetTarget, setResetTarget] = useState(null);
  const [newPassword, setNewPassword] = useState('');
  const [resetSubmitting, setResetSubmitting] = useState(false);
  const [resetError, setResetError] = useState('');

  const fetchRoles = useCallback(async () => {
    try {
      const list = await identityService.getRoles();
      setRoles(list || []);
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to load system roles.'));
    }
  }, [showError]);

  const fetchUsers = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await identityService.getUsers({
        page,
        pageSize: 10,
        search: debouncedSearch,
        role: roleFilter,
        isActive: statusFilter,
      });
      setUsersData(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load users.'));
    } finally {
      setLoading(false);
    }
  }, [page, debouncedSearch, roleFilter, statusFilter]);

  const fetchAuditLogs = useCallback(async () => {
    setLogsLoading(true);
    try {
      const data = await identityService.getAuditLogs({
        page: logsPage,
        pageSize: 15,
        action: logActionFilter,
        search: debouncedLogSearch,
      });
      setLogsData(data);
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to load audit logs.'));
    } finally {
      setLogsLoading(false);
    }
  }, [logsPage, logActionFilter, debouncedLogSearch, showError]);

  useEffect(() => {
    fetchRoles();
  }, [fetchRoles]);

  useEffect(() => {
    fetchUsers();
  }, [fetchUsers]);

  useEffect(() => {
    if (activeTab === 'audit') {
      fetchAuditLogs();
    }
  }, [activeTab, fetchAuditLogs]);

  const openCreateModal = () => {
    setEditingUser(null);
    setFormValues({
      fullName: '',
      username: '',
      email: '',
      password: '',
      role: 'Doctor',
      isActive: true,
    });
    setFormError('');
    setFormOpen(true);
  };

  const openEditModal = (userItem) => {
    setEditingUser(userItem);
    setFormValues({
      fullName: userItem.fullName,
      username: userItem.username,
      email: userItem.email,
      password: '',
      role: userItem.role,
      isActive: userItem.isActive,
    });
    setFormError('');
    setFormOpen(true);
  };

  const handleSaveUser = async (e) => {
    e.preventDefault();
    setFormError('');
    setSubmitting(true);
    try {
      if (editingUser) {
        await identityService.updateUser(editingUser.id, {
          fullName: formValues.fullName,
          email: formValues.email,
          role: formValues.role,
          isActive: formValues.isActive,
        });
        showSuccess(`Updated account '${editingUser.username}'.`);
      } else {
        await identityService.createUser(formValues);
        showSuccess(`Created user '${formValues.username}' with role ${formValues.role}.`);
      }
      setFormOpen(false);
      await fetchUsers();
      if (activeTab === 'audit') {
        await fetchAuditLogs();
      }
    } catch (err) {
      setFormError(getApiErrorMessage(err, 'Failed to save user account.'));
    } finally {
      setSubmitting(false);
    }
  };

  const handleToggleStatus = async (userItem) => {
    const nextState = !userItem.isActive;
    const actionLabel = nextState ? 'activate' : 'deactivate';
    if (!window.confirm(`Are you sure you want to ${actionLabel} account '${userItem.username}'?`)) {
      return;
    }

    try {
      await identityService.updateUserStatus(userItem.id, nextState);
      showSuccess(`User '${userItem.username}' is now ${nextState ? 'Active' : 'Inactive'}.`);
      await fetchUsers();
      if (activeTab === 'audit') {
        await fetchAuditLogs();
      }
    } catch (err) {
      showError(getApiErrorMessage(err, `Failed to ${actionLabel} user.`));
    }
  };

  const handleResetPassword = async (e) => {
    e.preventDefault();
    if (!resetTarget) return;
    setResetError('');
    setResetSubmitting(true);
    try {
      await identityService.resetUserPassword(resetTarget.id, newPassword);
      showSuccess(`Password reset completed for '${resetTarget.username}'.`);
      setResetTarget(null);
      setNewPassword('');
      if (activeTab === 'audit') {
        await fetchAuditLogs();
      }
    } catch (err) {
      setResetError(getApiErrorMessage(err, 'Failed to reset password.'));
    } finally {
      setResetSubmitting(false);
    }
  };

  const activeOnPage = usersData.items.filter((u) => u.isActive).length;
  const adminOnPage = usersData.items.filter((u) => u.role === 'Admin' && u.isActive).length;

  return (
    <div className="space-y-6">
      <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-xs flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div className="flex items-start gap-3">
          <div className="w-10 h-10 rounded-xl bg-teal-50 text-teal-700 border border-teal-200 flex items-center justify-center shrink-0">
            <UserCog className="w-5 h-5" />
          </div>
          <div>
            <h2 className="text-lg font-bold text-slate-900">User &amp; Role Management (6-Role RBAC)</h2>
            <p className="text-xs text-slate-500 mt-0.5">
              Manage staff and portal user accounts across Admin, Doctor, Nurse, FrontDesk, BillingStaff, and Patient roles.
            </p>
          </div>
        </div>

        <button
          type="button"
          onClick={openCreateModal}
          className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700 cursor-pointer self-start sm:self-auto"
        >
          <Plus className="w-4 h-4" />
          Add User
        </button>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-3 gap-4">
        <StatCard
          title="Matching Accounts"
          value={usersData.totalCount}
          subtitle="Stored in SQL Server dbo.Users"
          icon={Users}
          accent="blue"
        />
        <StatCard
          title="Recognized Roles"
          value={roles.length || 6}
          subtitle="Admin, Doctor, Nurse, FrontDesk, BillingStaff, Patient"
          icon={Shield}
          accent="emerald"
        />
        <StatCard
          title="Active (Current Page)"
          value={activeOnPage}
          subtitle={`${adminOnPage} active Admin(s) shown`}
          icon={UserCheck}
          accent="sky"
        />
      </div>

      <div className="flex items-center gap-2 border-b border-slate-200">
        <button
          type="button"
          onClick={() => setActiveTab('users')}
          className={`px-4 py-2.5 text-sm font-semibold border-b-2 transition-colors cursor-pointer ${
            activeTab === 'users'
              ? 'border-teal-600 text-teal-700'
              : 'border-transparent text-slate-500 hover:text-slate-700'
          }`}
        >
          Users Directory
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('audit')}
          className={`inline-flex items-center gap-1.5 px-4 py-2.5 text-sm font-semibold border-b-2 transition-colors cursor-pointer ${
            activeTab === 'audit'
              ? 'border-teal-600 text-teal-700'
              : 'border-transparent text-slate-500 hover:text-slate-700'
          }`}
        >
          <History className="w-4 h-4" />
          Identity Audit Logs
        </button>
      </div>

      {activeTab === 'users' ? (
        <div className="bg-white border border-slate-200 rounded-2xl shadow-xs overflow-hidden">
          <div className="p-4 border-b border-slate-200 flex flex-col md:flex-row gap-3">
            <div className="relative flex-1">
              <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={searchInput}
                onChange={(e) => {
                  setSearchInput(e.target.value);
                  setPage(1);
                }}
                placeholder="Search by full name, username, or email..."
                className="w-full pl-9 pr-3.5 py-2 text-sm border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-teal-500/30"
              />
            </div>

            <select
              value={roleFilter}
              onChange={(e) => {
                setRoleFilter(e.target.value);
                setPage(1);
              }}
              className="px-3 py-2 text-sm border border-slate-300 rounded-lg bg-white"
            >
              <option value="">All Roles</option>
              {roles.map((r) => (
                <option key={r.id} value={r.name}>
                  {r.name}
                </option>
              ))}
            </select>

            <select
              value={statusFilter}
              onChange={(e) => {
                setStatusFilter(e.target.value);
                setPage(1);
              }}
              className="px-3 py-2 text-sm border border-slate-300 rounded-lg bg-white"
            >
              <option value="">All Statuses</option>
              <option value="true">Active Only</option>
              <option value="false">Inactive Only</option>
            </select>
          </div>

          {loading ? (
            <div className="p-8">
              <LoadingSpinner label="Loading user accounts..." />
            </div>
          ) : error ? (
            <div className="p-6">
              <ErrorState title="Unable to Load Users" message={error} onRetry={fetchUsers} />
            </div>
          ) : usersData.items.length === 0 ? (
            <div className="p-8">
              <EmptyState
                icon={Users}
                title="No matching users found"
                description="Try clearing search or filter criteria, or create a new user account."
              />
            </div>
          ) : (
            <>
              <div className="overflow-x-auto">
                <table className="w-full text-left border-collapse">
                  <thead className="bg-slate-50 text-[11px] font-semibold uppercase tracking-wider text-slate-500 border-b border-slate-200">
                    <tr>
                      <th className="py-3 px-4">User</th>
                      <th className="py-3 px-4">Username</th>
                      <th className="py-3 px-4">Role</th>
                      <th className="py-3 px-4">Status</th>
                      <th className="py-3 px-4">Updated</th>
                      <th className="py-3 px-4 text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100 text-sm">
                    {usersData.items.map((item) => (
                      <tr key={item.id} className="hover:bg-slate-50/70">
                        <td className="py-3 px-4">
                          <p className="font-semibold text-slate-900">{item.fullName}</p>
                          <p className="text-xs text-slate-500">{item.email}</p>
                        </td>
                        <td className="py-3 px-4 font-mono text-xs text-slate-700">{item.username}</td>
                        <td className="py-3 px-4">
                          <span
                            className={`inline-block px-2.5 py-0.5 rounded-full text-xs font-semibold border ${
                              ROLE_BADGE_MAP[item.role] || 'bg-slate-100 text-slate-700 border-slate-200'
                            }`}
                          >
                            {item.role}
                          </span>
                        </td>
                        <td className="py-3 px-4">
                          <span
                            className={`inline-block px-2.5 py-0.5 rounded-full text-xs font-semibold ${
                              item.isActive
                                ? 'bg-emerald-50 text-emerald-700 border border-emerald-200'
                                : 'bg-red-50 text-red-700 border border-red-200'
                            }`}
                          >
                            {item.isActive ? 'Active' : 'Inactive'}
                          </span>
                        </td>
                        <td className="py-3 px-4 text-xs text-slate-500">{formatDateTime(item.updatedAt)}</td>
                        <td className="py-3 px-4">
                          <div className="flex items-center justify-end gap-2">
                            <button
                              type="button"
                              onClick={() => openEditModal(item)}
                              className="px-2.5 py-1 rounded-md border border-slate-200 text-xs font-medium text-slate-700 hover:bg-slate-100 cursor-pointer"
                            >
                              Edit
                            </button>
                            <button
                              type="button"
                              onClick={() => {
                                setResetTarget(item);
                                setNewPassword('');
                                setResetError('');
                              }}
                              className="inline-flex items-center gap-1 px-2.5 py-1 rounded-md border border-slate-200 text-xs font-medium text-slate-700 hover:bg-slate-100 cursor-pointer"
                            >
                              <KeyRound className="w-3 h-3" />
                              Reset
                            </button>
                            <button
                              type="button"
                              onClick={() => handleToggleStatus(item)}
                              className={`inline-flex items-center gap-1 px-2.5 py-1 rounded-md text-xs font-semibold border cursor-pointer ${
                                item.isActive
                                  ? 'border-red-200 text-red-700 hover:bg-red-50'
                                  : 'border-emerald-200 text-emerald-700 hover:bg-emerald-50'
                              }`}
                            >
                              {item.isActive ? <UserX className="w-3 h-3" /> : <UserCheck className="w-3 h-3" />}
                              {item.isActive ? 'Deactivate' : 'Activate'}
                            </button>
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div className="p-4 border-t border-slate-200">
                <Pagination
                  page={usersData.page}
                  totalPages={usersData.totalPages || Math.max(1, Math.ceil(usersData.totalCount / usersData.pageSize))}
                  totalCount={usersData.totalCount}
                  pageSize={usersData.pageSize}
                  onPageChange={setPage}
                />
              </div>
            </>
          )}
        </div>
      ) : (
        <div className="bg-white border border-slate-200 rounded-2xl shadow-xs overflow-hidden">
          <div className="p-4 border-b border-slate-200 flex flex-col md:flex-row gap-3">
            <div className="relative flex-1">
              <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={logSearch}
                onChange={(e) => {
                  setLogSearch(e.target.value);
                  setLogsPage(1);
                }}
                placeholder="Search actor, action, or event details..."
                className="w-full pl-9 pr-3.5 py-2 text-sm border border-slate-300 rounded-lg focus:outline-none focus:ring-2 focus:ring-teal-500/30"
              />
            </div>

            <select
              value={logActionFilter}
              onChange={(e) => {
                setLogActionFilter(e.target.value);
                setLogsPage(1);
              }}
              className="px-3 py-2 text-sm border border-slate-300 rounded-lg bg-white"
            >
              <option value="">All Actions</option>
              {AUDIT_ACTIONS.map((act) => (
                <option key={act} value={act}>
                  {act}
                </option>
              ))}
            </select>
          </div>

          {logsLoading ? (
            <div className="p-8">
              <LoadingSpinner label="Loading identity audit logs..." />
            </div>
          ) : logsData.items.length === 0 ? (
            <div className="p-8">
              <EmptyState
                icon={History}
                title="No audit events found"
                description="Sign-ins and user/settings administration actions appear here automatically."
              />
            </div>
          ) : (
            <>
              <div className="overflow-x-auto">
                <table className="w-full text-left border-collapse">
                  <thead className="bg-slate-50 text-[11px] font-semibold uppercase tracking-wider text-slate-500 border-b border-slate-200">
                    <tr>
                      <th className="py-3 px-4">Timestamp</th>
                      <th className="py-3 px-4">Actor</th>
                      <th className="py-3 px-4">Action</th>
                      <th className="py-3 px-4">Target</th>
                      <th className="py-3 px-4">Details</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100 text-xs">
                    {logsData.items.map((log) => (
                      <tr key={log.id} className="hover:bg-slate-50/70">
                        <td className="py-3 px-4 text-slate-500 whitespace-nowrap">
                          {formatDateTime(log.createdAt)}
                        </td>
                        <td className="py-3 px-4">
                          <span className="font-semibold text-slate-800">{log.actorUsername || 'System'}</span>
                          {log.actorRole && <span className="text-slate-500"> ({log.actorRole})</span>}
                        </td>
                        <td className="py-3 px-4">
                          <span className="px-2 py-0.5 rounded-md bg-slate-100 text-slate-700 font-semibold">
                            {log.action}
                          </span>
                        </td>
                        <td className="py-3 px-4 text-slate-600">
                          {log.entityType}
                          {log.entityId ? ` #${log.entityId}` : ''}
                        </td>
                        <td className="py-3 px-4 text-slate-700">{log.details}</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div className="p-4 border-t border-slate-200">
                <Pagination
                  page={logsData.page}
                  totalPages={logsData.totalPages || Math.max(1, Math.ceil(logsData.totalCount / logsData.pageSize))}
                  totalCount={logsData.totalCount}
                  pageSize={logsData.pageSize}
                  onPageChange={setLogsPage}
                />
              </div>
            </>
          )}
        </div>
      )}

      {formOpen && (
        <div className="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl w-full max-w-md shadow-xl border border-slate-200 overflow-hidden">
            <div className="px-5 py-4 border-b border-slate-200 flex items-center justify-between">
              <h3 className="text-base font-bold text-slate-900">
                {editingUser ? `Edit User (${editingUser.username})` : 'Create New User Account'}
              </h3>
              <button
                type="button"
                onClick={() => setFormOpen(false)}
                className="p-1 text-slate-400 hover:text-slate-600 cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <form onSubmit={handleSaveUser} className="p-5 space-y-4">
              {formError && (
                <div className="p-3 rounded-lg bg-red-50 border border-red-200 text-xs text-red-800">
                  {formError}
                </div>
              )}

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">Full Name *</label>
                <input
                  type="text"
                  required
                  value={formValues.fullName}
                  onChange={(e) => setFormValues((prev) => ({ ...prev, fullName: e.target.value }))}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              {!editingUser && (
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">Username *</label>
                  <input
                    type="text"
                    required
                    value={formValues.username}
                    onChange={(e) => setFormValues((prev) => ({ ...prev, username: e.target.value }))}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  />
                </div>
              )}

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">Email *</label>
                <input
                  type="email"
                  required
                  value={formValues.email}
                  onChange={(e) => setFormValues((prev) => ({ ...prev, email: e.target.value }))}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>

              {!editingUser && (
                <div>
                  <label className="block text-xs font-semibold text-slate-700 mb-1">
                    Password * (min 6 chars, upper + lower + digit)
                  </label>
                  <input
                    type="password"
                    required
                    value={formValues.password}
                    onChange={(e) => setFormValues((prev) => ({ ...prev, password: e.target.value }))}
                    className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                  />
                </div>
              )}

              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">Role *</label>
                <select
                  value={formValues.role}
                  onChange={(e) => setFormValues((prev) => ({ ...prev, role: e.target.value }))}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg bg-white"
                >
                  {roles.map((r) => (
                    <option key={r.id} value={r.name}>
                      {r.name}
                    </option>
                  ))}
                </select>
              </div>

              <label className="flex items-center gap-2 text-sm text-slate-700">
                <input
                  type="checkbox"
                  checked={formValues.isActive}
                  onChange={(e) => setFormValues((prev) => ({ ...prev, isActive: e.target.checked }))}
                  className="rounded border-slate-300 text-teal-600"
                />
                Account Active
              </label>

              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setFormOpen(false)}
                  className="px-4 py-2 rounded-lg border border-slate-300 text-sm font-semibold text-slate-700 hover:bg-slate-50 cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={submitting}
                  className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700 disabled:opacity-60 cursor-pointer"
                >
                  {submitting && <Loader2 className="w-4 h-4 animate-spin" />}
                  {editingUser ? 'Save Changes' : 'Create User'}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {resetTarget && (
        <div className="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl w-full max-w-sm shadow-xl border border-slate-200 overflow-hidden">
            <div className="px-5 py-4 border-b border-slate-200 flex items-center justify-between">
              <h3 className="text-base font-bold text-slate-900">Reset Password ({resetTarget.username})</h3>
              <button
                type="button"
                onClick={() => setResetTarget(null)}
                className="p-1 text-slate-400 hover:text-slate-600 cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
            </div>
            <form onSubmit={handleResetPassword} className="p-5 space-y-4">
              {resetError && (
                <div className="p-3 rounded-lg bg-red-50 border border-red-200 text-xs text-red-800">
                  {resetError}
                </div>
              )}
              <div>
                <label className="block text-xs font-semibold text-slate-700 mb-1">
                  New Password * (upper + lower + digit)
                </label>
                <input
                  type="password"
                  required
                  value={newPassword}
                  onChange={(e) => setNewPassword(e.target.value)}
                  className="w-full px-3 py-2 text-sm border border-slate-300 rounded-lg"
                />
              </div>
              <div className="flex justify-end gap-2">
                <button
                  type="button"
                  onClick={() => setResetTarget(null)}
                  className="px-4 py-2 rounded-lg border border-slate-300 text-sm font-semibold text-slate-700 hover:bg-slate-50 cursor-pointer"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={resetSubmitting}
                  className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700 disabled:opacity-60 cursor-pointer"
                >
                  {resetSubmitting && <Loader2 className="w-4 h-4 animate-spin" />}
                  Reset Password
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
