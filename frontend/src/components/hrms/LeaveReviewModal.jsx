import { useState } from 'react';
import { CheckCircle2, FileText, Loader2, X, XCircle } from 'lucide-react';
import { formatDate, formatDateTime } from '../../utils/dateUtils';
import StatusBadge from '../common/StatusBadge';

export default function LeaveReviewModal({
  leave,
  initialMode = 'view',
  onClose,
  onApprove,
  onReject,
  isSubmitting = false,
  backendError = '',
}) {
  const [mode, setMode] = useState(initialMode);
  const [notes, setNotes] = useState('');
  const [clientError, setClientError] = useState('');

  if (!leave) return null;

  const activeError = clientError || backendError;
  const isPending = leave.status === 'Pending';

  const handleConfirmApprove = () => {
    setClientError('');
    const confirmed = window.confirm(
      `Approve leave request #${leave.id} for ${leave.employeeName} (${leave.employeeCode})? Eligible working days will be marked PaidLeave in Attendance.`
    );
    if (!confirmed) return;
    onApprove(leave.id, notes.trim() || null);
  };

  const handleConfirmReject = (e) => {
    e.preventDefault();
    setClientError('');
    const trimmed = notes.trim();
    if (trimmed.length < 3) {
      setClientError('Please provide a rejection reason (at least 3 characters).');
      return;
    }

    const confirmed = window.confirm(
      `Reject leave request #${leave.id} for ${leave.employeeName} (${leave.employeeCode})?`
    );
    if (!confirmed) return;
    onReject(leave.id, trimmed);
  };

  return (
    <div className="fixed inset-0 z-50 bg-slate-900/50 flex items-center justify-center p-4">
      <div className="bg-white rounded-2xl border border-slate-200 max-w-xl w-full shadow-xl overflow-hidden">
        <div className="px-6 py-4 border-b border-slate-200 flex items-center justify-between">
          <div className="flex items-center gap-2.5">
            <div className="w-8 h-8 rounded-lg bg-teal-50 text-teal-600 flex items-center justify-center">
              <FileText className="w-4 h-4" />
            </div>
            <div>
              <h3 className="text-base font-bold text-slate-900">
                Leave Request #{leave.id}
              </h3>
              <p className="text-xs text-slate-500">
                Applied on {formatDateTime(leave.createdAt)}
              </p>
            </div>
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

        <div className="p-6 space-y-4 max-h-[80vh] overflow-y-auto">
          {activeError && (
            <div className="p-3 rounded-xl bg-red-50 border border-red-200 text-xs text-red-800">
              {activeError}
            </div>
          )}

          <div className="p-4 rounded-xl bg-slate-50 border border-slate-200 grid grid-cols-1 sm:grid-cols-2 gap-3 text-sm">
            <div>
              <p className="text-xs text-slate-500">Employee</p>
              <p className="font-semibold text-slate-900">
                {leave.employeeName}{' '}
                <span className="font-mono text-xs text-teal-700">({leave.employeeCode})</span>
              </p>
              <p className="text-xs text-slate-500 mt-0.5">
                {leave.departmentName} · {leave.designation}
              </p>
            </div>
            <div className="sm:text-right">
              <p className="text-xs text-slate-500 mb-1">Current Status</p>
              <StatusBadge status={leave.status} />
            </div>

            <div>
              <p className="text-xs text-slate-500">Leave Type</p>
              <p className="font-semibold text-slate-800">{leave.leaveType}</p>
            </div>
            <div>
              <p className="text-xs text-slate-500">Duration</p>
              <p className="font-semibold text-slate-800">
                {formatDate(leave.fromDate)} — {formatDate(leave.toDate)} ({leave.leaveDays} working day(s))
              </p>
            </div>

            <div className="sm:col-span-2">
              <p className="text-xs text-slate-500">Reason</p>
              <p className="text-slate-800 mt-0.5 whitespace-pre-wrap">{leave.reason}</p>
            </div>
          </div>

          {!isPending && (
            <div className="p-4 rounded-xl border border-slate-200 bg-white space-y-2 text-sm">
              <p className="text-xs font-semibold uppercase tracking-wider text-slate-400">
                Review Decision
              </p>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <p className="text-xs text-slate-500">Reviewed By</p>
                  <p className="font-medium text-slate-800">{leave.reviewedByName || 'Admin'}</p>
                </div>
                <div>
                  <p className="text-xs text-slate-500">Reviewed At</p>
                  <p className="font-medium text-slate-800">{formatDateTime(leave.reviewedAt)}</p>
                </div>
              </div>
              {leave.reviewerNotes && (
                <div>
                  <p className="text-xs text-slate-500">
                    {leave.status === 'Rejected' ? 'Rejection Reason' : 'Reviewer Notes'}
                  </p>
                  <p className="text-slate-800 mt-0.5">{leave.reviewerNotes}</p>
                </div>
              )}
            </div>
          )}

          {isPending && mode === 'approve' && (
            <div className="p-4 rounded-xl border border-emerald-200 bg-emerald-50/50 space-y-3">
              <p className="text-xs font-medium text-emerald-900">
                Approving will mark {leave.leaveDays} eligible working day(s) as{' '}
                <span className="font-semibold">PaidLeave</span> in Attendance. Existing Present or manually updated attendance dates are preserved automatically.
              </p>
              <div>
                <label className="block text-xs font-medium text-slate-700 mb-1">
                  Reviewer Notes (Optional)
                </label>
                <textarea
                  rows={2}
                  maxLength={500}
                  value={notes}
                  onChange={(e) => setNotes(e.target.value)}
                  placeholder="Optional approval note..."
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 bg-white text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
                />
              </div>
              <div className="flex items-center justify-end gap-2">
                <button
                  type="button"
                  onClick={() => {
                    setClientError('');
                    setMode('view');
                  }}
                  disabled={isSubmitting}
                  className="px-3.5 py-2 rounded-lg border border-slate-300 bg-white text-xs font-medium text-slate-700 hover:bg-slate-50 cursor-pointer"
                >
                  Back
                </button>
                <button
                  type="button"
                  onClick={handleConfirmApprove}
                  disabled={isSubmitting}
                  className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-emerald-600 text-white text-xs font-semibold hover:bg-emerald-700 disabled:opacity-60 cursor-pointer"
                >
                  {isSubmitting ? (
                    <Loader2 className="w-4 h-4 animate-spin" />
                  ) : (
                    <CheckCircle2 className="w-4 h-4" />
                  )}
                  Confirm Approval
                </button>
              </div>
            </div>
          )}

          {isPending && mode === 'reject' && (
            <form
              onSubmit={handleConfirmReject}
              className="p-4 rounded-xl border border-red-200 bg-red-50/50 space-y-3"
            >
              <p className="text-xs font-medium text-red-900">
                Rejecting this leave request will not modify any Attendance records.
              </p>
              <div>
                <label className="block text-xs font-medium text-slate-700 mb-1">
                  Rejection Reason <span className="text-red-500">*</span>
                </label>
                <textarea
                  rows={2}
                  maxLength={500}
                  value={notes}
                  onChange={(e) => setNotes(e.target.value)}
                  placeholder="Enter reason for rejecting this leave request..."
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 bg-white text-sm focus:outline-none focus:ring-2 focus:ring-red-100 focus:border-red-500"
                />
              </div>
              <div className="flex items-center justify-end gap-2">
                <button
                  type="button"
                  onClick={() => {
                    setClientError('');
                    setMode('view');
                  }}
                  disabled={isSubmitting}
                  className="px-3.5 py-2 rounded-lg border border-slate-300 bg-white text-xs font-medium text-slate-700 hover:bg-slate-50 cursor-pointer"
                >
                  Back
                </button>
                <button
                  type="submit"
                  disabled={isSubmitting}
                  className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-red-600 text-white text-xs font-semibold hover:bg-red-700 disabled:opacity-60 cursor-pointer"
                >
                  {isSubmitting ? (
                    <Loader2 className="w-4 h-4 animate-spin" />
                  ) : (
                    <XCircle className="w-4 h-4" />
                  )}
                  Confirm Rejection
                </button>
              </div>
            </form>
          )}
        </div>

        {(!isPending || mode === 'view') && (
          <div className="px-6 py-4 border-t border-slate-200 bg-slate-50 flex items-center justify-between gap-2">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 rounded-lg border border-slate-300 bg-white text-xs font-semibold text-slate-700 hover:bg-slate-100 cursor-pointer"
            >
              Close
            </button>

            {isPending && mode === 'view' && (
              <div className="flex items-center gap-2">
                <button
                  type="button"
                  onClick={() => {
                    setClientError('');
                    setMode('reject');
                  }}
                  className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg border border-red-200 bg-red-50 text-red-700 text-xs font-semibold hover:bg-red-100 cursor-pointer"
                >
                  <XCircle className="w-4 h-4" />
                  Reject
                </button>
                <button
                  type="button"
                  onClick={() => {
                    setClientError('');
                    setMode('approve');
                  }}
                  className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-emerald-600 text-white text-xs font-semibold hover:bg-emerald-700 cursor-pointer"
                >
                  <CheckCircle2 className="w-4 h-4" />
                  Approve
                </button>
              </div>
            )}
          </div>
        )}
      </div>
    </div>
  );
}
