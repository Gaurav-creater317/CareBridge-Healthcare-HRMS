import { useCallback, useEffect, useState } from 'react';
import {
  CalendarOff,
  CheckCircle2,
  Clock,
  Eye,
  FileText,
  Plus,
  Search,
  X,
  XCircle,
} from 'lucide-react';
import leaveService from '../../services/leaveService';
import employeeService from '../../services/employeeService';
import { getApiErrorMessage } from '../../services/api';
import { formatDate } from '../../utils/dateUtils';
import useDebounce from '../../hooks/useDebounce';
import useToast from '../../hooks/useToast';
import StatCard from '../../components/common/StatCard';
import StatusBadge from '../../components/common/StatusBadge';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';
import LeaveApplyModal from '../../components/hrms/LeaveApplyModal';
import LeaveReviewModal from '../../components/hrms/LeaveReviewModal';

const LEAVE_TYPES = ['Sick', 'Casual', 'Earned', 'Unpaid'];
const LEAVE_STATUSES = ['Pending', 'Approved', 'Rejected'];

export default function LeaveRequests() {
  const { showSuccess, showError } = useToast();

  const [searchInput, setSearchInput] = useState('');
  const debouncedSearch = useDebounce(searchInput, 350);
  const [departmentFilter, setDepartmentFilter] = useState('');
  const [leaveTypeFilter, setLeaveTypeFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [fromDateFilter, setFromDateFilter] = useState('');
  const [toDateFilter, setToDateFilter] = useState('');

  const [leaveData, setLeaveData] = useState(null);
  const [departments, setDepartments] = useState([]);
  const [activeEmployees, setActiveEmployees] = useState([]);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [showApplyModal, setShowApplyModal] = useState(false);
  const [reviewState, setReviewState] = useState(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [modalError, setModalError] = useState('');

  useEffect(() => {
    Promise.all([
      employeeService.getDepartments(),
      employeeService.getEmployees({ page: 1, pageSize: 100, status: 'Active' }),
    ])
      .then(([deptData, empData]) => {
        setDepartments(deptData || []);
        setActiveEmployees(empData?.items || []);
      })
      .catch(() => {
        showError('Unable to load departments or active employees.');
      });
  }, [showError]);

  const fetchLeaves = useCallback(async () => {
    if (fromDateFilter && toDateFilter && toDateFilter < fromDateFilter) {
      setError('End date filter cannot be earlier than start date filter.');
      setLoading(false);
      return;
    }

    setLoading(true);
    setError('');
    try {
      const data = await leaveService.getLeaves({
        search: debouncedSearch,
        departmentId: departmentFilter,
        leaveType: leaveTypeFilter,
        status: statusFilter,
        fromDate: fromDateFilter,
        toDate: toDateFilter,
      });
      setLeaveData(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load leave requests.'));
    } finally {
      setLoading(false);
    }
  }, [
    debouncedSearch,
    departmentFilter,
    leaveTypeFilter,
    statusFilter,
    fromDateFilter,
    toDateFilter,
  ]);

  useEffect(() => {
    fetchLeaves();
  }, [fetchLeaves]);

  const handleApplyLeave = async (payload) => {
    setIsSubmitting(true);
    setModalError('');
    try {
      await leaveService.createLeave(payload);
      showSuccess('Leave request submitted successfully.');
      setShowApplyModal(false);
      await fetchLeaves();
    } catch (err) {
      const msg = getApiErrorMessage(err, 'Failed to submit leave request.');
      setModalError(msg);
      showError(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleApproveLeave = async (id, reviewerNotes) => {
    setIsSubmitting(true);
    setModalError('');
    try {
      const result = await leaveService.approveLeave(id, { reviewerNotes });
      showSuccess(result.message || 'Leave request approved.');
      setReviewState(null);
      await fetchLeaves();
    } catch (err) {
      const msg = getApiErrorMessage(err, 'Failed to approve leave request.');
      setModalError(msg);
      showError(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleRejectLeave = async (id, reviewerNotes) => {
    setIsSubmitting(true);
    setModalError('');
    try {
      await leaveService.rejectLeave(id, { reviewerNotes });
      showSuccess('Leave request rejected.');
      setReviewState(null);
      await fetchLeaves();
    } catch (err) {
      const msg = getApiErrorMessage(err, 'Failed to reject leave request.');
      setModalError(msg);
      showError(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  const openReviewModal = (leave, mode) => {
    setModalError('');
    setReviewState({ leave, mode });
  };

  const hasFilters = Boolean(
    debouncedSearch ||
      departmentFilter ||
      leaveTypeFilter ||
      statusFilter ||
      fromDateFilter ||
      toDateFilter
  );

  const clearFilters = () => {
    setSearchInput('');
    setDepartmentFilter('');
    setLeaveTypeFilter('');
    setStatusFilter('');
    setFromDateFilter('');
    setToDateFilter('');
  };

  const items = leaveData?.items || [];

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-teal-50 text-teal-600 flex items-center justify-center">
            <CalendarOff className="w-5 h-5" />
          </div>
          <div>
            <h2 className="text-lg font-bold text-slate-900">Leave Requests Management</h2>
            <p className="text-sm text-slate-500">
              Submit, review, approve, or reject staff leave requests with automatic attendance sync.
            </p>
          </div>
        </div>

        <button
          type="button"
          onClick={() => {
            setModalError('');
            setShowApplyModal(true);
          }}
          className="inline-flex items-center gap-2 px-4 py-2.5 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700 cursor-pointer self-start sm:self-auto"
        >
          <Plus className="w-4 h-4" />
          Apply Leave
        </button>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        <StatCard
          title="Total Requests"
          value={leaveData?.totalRequests ?? 0}
          subtitle="All submitted leaves"
          icon={FileText}
          accent="blue"
        />
        <StatCard
          title="Pending Review"
          value={leaveData?.pendingCount ?? 0}
          subtitle="Awaiting admin action"
          icon={Clock}
          accent="amber"
        />
        <StatCard
          title="Approved"
          value={leaveData?.approvedCount ?? 0}
          subtitle="Synced with attendance"
          icon={CheckCircle2}
          accent="emerald"
        />
        <StatCard
          title="Rejected"
          value={leaveData?.rejectedCount ?? 0}
          subtitle="Declined requests"
          icon={XCircle}
          accent="sky"
        />
      </div>

      <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs space-y-3">
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-3">
          <div className="relative">
            <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
            <input
              type="text"
              value={searchInput}
              onChange={(e) => setSearchInput(e.target.value)}
              placeholder="Search Employee Code or name..."
              className="w-full pl-9 pr-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
            />
          </div>

          <select
            value={departmentFilter}
            onChange={(e) => setDepartmentFilter(e.target.value)}
            className="px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
          >
            <option value="">All Departments</option>
            {departments.map((dept) => (
              <option key={dept.id} value={dept.id}>
                {dept.name}
              </option>
            ))}
          </select>

          <select
            value={leaveTypeFilter}
            onChange={(e) => setLeaveTypeFilter(e.target.value)}
            className="px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
          >
            <option value="">All Leave Types</option>
            {LEAVE_TYPES.map((lt) => (
              <option key={lt} value={lt}>
                {lt}
              </option>
            ))}
          </select>

          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            className="px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
          >
            <option value="">All Statuses</option>
            {LEAVE_STATUSES.map((st) => (
              <option key={st} value={st}>
                {st}
              </option>
            ))}
          </select>
        </div>

        <div className="flex flex-wrap items-center gap-3">
          <div className="flex items-center gap-2">
            <span className="text-xs font-medium text-slate-500">From:</span>
            <input
              type="date"
              value={fromDateFilter}
              onChange={(e) => setFromDateFilter(e.target.value)}
              aria-label="Filter from date"
              className="px-3 py-1.5 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
            />
          </div>

          <div className="flex items-center gap-2">
            <span className="text-xs font-medium text-slate-500">To:</span>
            <input
              type="date"
              value={toDateFilter}
              onChange={(e) => setToDateFilter(e.target.value)}
              aria-label="Filter to date"
              className="px-3 py-1.5 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
            />
          </div>

          {hasFilters && (
            <button
              type="button"
              onClick={clearFilters}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-lg border border-slate-300 text-xs font-medium text-slate-600 hover:bg-slate-50 cursor-pointer ml-auto"
            >
              <X className="w-3.5 h-3.5" />
              Clear Filters
            </button>
          )}
        </div>
      </div>

      {loading ? (
        <LoadingSpinner label="Loading leave requests..." />
      ) : error ? (
        <ErrorState
          title="Unable to load leave requests"
          message={error}
          onRetry={fetchLeaves}
        />
      ) : items.length === 0 ? (
        <EmptyState
          icon={CalendarOff}
          title={hasFilters ? 'No matching leave requests' : 'No leave requests yet'}
          description={
            hasFilters
              ? 'Try adjusting or clearing your search, status, or date filters.'
              : 'Click "Apply Leave" to create the first employee leave request.'
          }
        />
      ) : (
        <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-4 py-3.5 font-semibold">ID</th>
                  <th className="px-4 py-3.5 font-semibold">Employee Code</th>
                  <th className="px-4 py-3.5 font-semibold">Employee Name</th>
                  <th className="px-4 py-3.5 font-semibold">Department</th>
                  <th className="px-4 py-3.5 font-semibold">Leave Type</th>
                  <th className="px-4 py-3.5 font-semibold">Dates</th>
                  <th className="px-4 py-3.5 font-semibold">Days</th>
                  <th className="px-4 py-3.5 font-semibold">Reason</th>
                  <th className="px-4 py-3.5 font-semibold">Applied Date</th>
                  <th className="px-4 py-3.5 font-semibold">Status</th>
                  <th className="px-4 py-3.5 font-semibold text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {items.map((item) => (
                  <tr key={item.id} className="hover:bg-slate-50/80 transition-colors">
                    <td className="px-4 py-3.5 font-mono text-xs text-slate-500">#{item.id}</td>
                    <td className="px-4 py-3.5 font-mono text-xs font-semibold text-teal-700">
                      {item.employeeCode}
                    </td>
                    <td className="px-4 py-3.5 font-medium text-slate-900">{item.employeeName}</td>
                    <td className="px-4 py-3.5 text-slate-600">{item.departmentName}</td>
                    <td className="px-4 py-3.5 font-medium text-slate-700">{item.leaveType}</td>
                    <td className="px-4 py-3.5 text-xs text-slate-600 whitespace-nowrap">
                      {formatDate(item.fromDate)} — {formatDate(item.toDate)}
                    </td>
                    <td className="px-4 py-3.5 font-semibold text-slate-800">
                      {item.leaveDays}
                    </td>
                    <td className="px-4 py-3.5 text-slate-600 max-w-xs truncate" title={item.reason}>
                      {item.reason}
                    </td>
                    <td className="px-4 py-3.5 text-xs text-slate-500 whitespace-nowrap">
                      {formatDate(item.createdAt)}
                    </td>
                    <td className="px-4 py-3.5">
                      <StatusBadge status={item.status} />
                    </td>
                    <td className="px-4 py-3.5 text-right whitespace-nowrap">
                      <div className="inline-flex items-center gap-1">
                        <button
                          type="button"
                          onClick={() => openReviewModal(item, 'view')}
                          className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-slate-700 hover:bg-slate-100 cursor-pointer"
                        >
                          <Eye className="w-3.5 h-3.5" />
                          View
                        </button>
                        {item.status === 'Pending' && (
                          <>
                            <button
                              type="button"
                              onClick={() => openReviewModal(item, 'approve')}
                              className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-emerald-700 hover:bg-emerald-50 cursor-pointer"
                            >
                              <CheckCircle2 className="w-3.5 h-3.5" />
                              Approve
                            </button>
                            <button
                              type="button"
                              onClick={() => openReviewModal(item, 'reject')}
                              className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-red-700 hover:bg-red-50 cursor-pointer"
                            >
                              <XCircle className="w-3.5 h-3.5" />
                              Reject
                            </button>
                          </>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {showApplyModal && (
        <LeaveApplyModal
          employees={activeEmployees}
          onClose={() => {
            setShowApplyModal(false);
            setModalError('');
          }}
          onSubmit={handleApplyLeave}
          isSubmitting={isSubmitting}
          backendError={modalError}
        />
      )}

      {reviewState && (
        <LeaveReviewModal
          leave={reviewState.leave}
          initialMode={reviewState.mode}
          onClose={() => {
            setReviewState(null);
            setModalError('');
          }}
          onApprove={handleApproveLeave}
          onReject={handleRejectLeave}
          isSubmitting={isSubmitting}
          backendError={modalError}
        />
      )}
    </div>
  );
}
