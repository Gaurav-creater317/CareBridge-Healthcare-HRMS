import { useEffect, useState } from 'react';
import { Loader2, X, Clock, CalendarCheck } from 'lucide-react';
import { getTodayIsoDate } from '../../utils/dateUtils';

const ATTENDANCE_STATUSES = ['Present', 'HalfDay', 'Absent', 'PaidLeave'];

function toTimeInputValue(timeValue) {
  if (!timeValue) return '';
  return String(timeValue).slice(0, 5);
}

function toApiTime(timeValue) {
  if (!timeValue) return null;
  const trimmed = String(timeValue).trim();
  if (trimmed.length === 5) return `${trimmed}:00`;
  return trimmed;
}

function toMinutes(hhmm) {
  const [h, m] = String(hhmm).split(':').map(Number);
  return h * 60 + m;
}

function validateCheckInWindow(checkIn, shift) {
  const inMin = toMinutes(checkIn);
  if (shift === 'Night') {
    const validNight = inMin >= 18 * 60 || inMin <= 1 * 60;
    if (!validNight) {
      return 'Night shift (9:00 PM - 6:00 AM) check-in must be between 06:00 PM and 01:00 AM.';
    }
    return '';
  }

  if (inMin < 6 * 60 || inMin > 16 * 60) {
    return 'Day shift (9:00 AM - 6:00 PM) check-in must be between 06:00 AM and 04:00 PM.';
  }
  return '';
}

function validateCheckOutWindow(checkOut, shift) {
  const outMin = toMinutes(checkOut);
  if (shift === 'Night') {
    const validNight = outMin >= 19 * 60 || outMin <= 10 * 60;
    if (!validNight) {
      return 'Night shift (9:00 PM - 6:00 AM) check-out must be between 07:00 PM and 10:00 AM.';
    }
    return '';
  }

  if (outMin < 9 * 60 || outMin > 23 * 60) {
    return 'Day shift (9:00 AM - 6:00 PM) check-out must be between 09:00 AM and 11:00 PM.';
  }
  return '';
}

function validateShiftTimeRange(checkIn, checkOut, shift) {
  const inMin = toMinutes(checkIn);
  const outMin = toMinutes(checkOut);

  if (outMin === inMin) {
    return 'Check-out time must be later than check-in time.';
  }

  if (outMin > inMin) {
    if (shift === 'Night' && outMin - inMin > 16 * 60) {
      return 'Check-out time must be later than check-in time (night shift overnight limit is 16 hours).';
    }
    return '';
  }

  if (shift === 'Night') {
    const overnightMinutes = 1440 - inMin + outMin;
    if (overnightMinutes <= 16 * 60) {
      return '';
    }
    return 'Check-out time must be later than check-in time (night shift overnight limit is 16 hours).';
  }

  return 'Check-out time must be later than check-in time.';
}

function getCurrentTimeHHmm() {
  const now = new Date();
  const hh = String(now.getHours()).padStart(2, '0');
  const mm = String(now.getMinutes()).padStart(2, '0');
  return `${hh}:${mm}`;
}

export default function AttendanceFormModal({
  mode,
  selectedItem,
  employees = [],
  defaultDate,
  onClose,
  onSubmit,
  isSubmitting = false,
  backendError = '',
}) {
  const [employeeId, setEmployeeId] = useState(
    selectedItem?.employeeId ? String(selectedItem.employeeId) : ''
  );
  const [date, setDate] = useState(selectedItem?.date || defaultDate || getTodayIsoDate());
  const [status, setStatus] = useState(
    selectedItem?.status && selectedItem.status !== 'NotMarked'
      ? selectedItem.status
      : 'Present'
  );
  const [checkInTime, setCheckInTime] = useState(
    mode === 'checkin'
      ? getCurrentTimeHHmm()
      : toTimeInputValue(selectedItem?.checkInTime)
  );
  const [checkOutTime, setCheckOutTime] = useState(
    mode === 'checkout'
      ? getCurrentTimeHHmm()
      : toTimeInputValue(selectedItem?.checkOutTime)
  );
  const [remarks, setRemarks] = useState(selectedItem?.remarks || '');
  const [clientError, setClientError] = useState('');

  useEffect(() => {
    setClientError('');
  }, [mode, selectedItem]);

  const selectedEmployee = employees.find((emp) => String(emp.id) === String(employeeId));
  const activeShift = selectedItem?.shift || selectedEmployee?.shift || 'Day';
  const isStatusWithoutTimes = status === 'Absent' || status === 'PaidLeave';

  const handleStatusChange = (nextStatus) => {
    setStatus(nextStatus);
    if (nextStatus === 'Absent' || nextStatus === 'PaidLeave') {
      setCheckInTime('');
      setCheckOutTime('');
    }
  };

  const handleSubmit = (e) => {
    e.preventDefault();
    setClientError('');

    if ((mode === 'mark' || mode === 'checkin' || mode === 'checkout') && !employeeId) {
      setClientError('Please select an employee.');
      return;
    }

    if (mode !== 'edit' && !date) {
      setClientError('Attendance date is required.');
      return;
    }

    if (mode === 'checkin') {
      if (!checkInTime) {
        setClientError('Check-in time is required.');
        return;
      }
      const inErr = validateCheckInWindow(checkInTime, activeShift);
      if (inErr) {
        setClientError(inErr);
        return;
      }
      onSubmit({
        employeeId: Number(employeeId),
        date,
        checkInTime: toApiTime(checkInTime),
        remarks: remarks.trim() || null,
      });
      return;
    }

    if (mode === 'checkout') {
      if (!checkOutTime) {
        setClientError('Check-out time is required.');
        return;
      }
      const outErr = validateCheckOutWindow(checkOutTime, activeShift);
      if (outErr) {
        setClientError(outErr);
        return;
      }
      if (selectedItem?.checkInTime) {
        const rangeError = validateShiftTimeRange(
          toTimeInputValue(selectedItem.checkInTime),
          checkOutTime,
          activeShift
        );
        if (rangeError) {
          setClientError(rangeError);
          return;
        }
      }
      onSubmit({
        employeeId: Number(employeeId),
        date,
        checkOutTime: toApiTime(checkOutTime),
        remarks: remarks.trim() || null,
      });
      return;
    }

    if (!isStatusWithoutTimes) {
      if (checkInTime) {
        const inErr = validateCheckInWindow(checkInTime, activeShift);
        if (inErr) {
          setClientError(inErr);
          return;
        }
      }
      if (checkOutTime && !checkInTime) {
        setClientError('Check-out time cannot be set without check-in time.');
        return;
      }
      if (checkOutTime) {
        const outErr = validateCheckOutWindow(checkOutTime, activeShift);
        if (outErr) {
          setClientError(outErr);
          return;
        }
      }
      if (checkInTime && checkOutTime) {
        const rangeError = validateShiftTimeRange(checkInTime, checkOutTime, activeShift);
        if (rangeError) {
          setClientError(rangeError);
          return;
        }
      }
    }

    if (mode === 'edit') {
      const confirmed = window.confirm(
        `Confirm updating attendance for ${selectedItem?.employeeName} (${selectedItem?.employeeCode}) on ${date}?`
      );
      if (!confirmed) return;

      onSubmit({
        status,
        checkInTime: !isStatusWithoutTimes && checkInTime ? toApiTime(checkInTime) : null,
        checkOutTime: !isStatusWithoutTimes && checkOutTime ? toApiTime(checkOutTime) : null,
        remarks: remarks.trim() || null,
      });
      return;
    }

    onSubmit({
      employeeId: Number(employeeId),
      date,
      status,
      checkInTime: !isStatusWithoutTimes && checkInTime ? toApiTime(checkInTime) : null,
      checkOutTime: !isStatusWithoutTimes && checkOutTime ? toApiTime(checkOutTime) : null,
      remarks: remarks.trim() || null,
    });
  };

  const titleMap = {
    mark: 'Mark Employee Attendance',
    edit: 'Update / Regularize Attendance',
    checkin: 'Record Employee Check-In',
    checkout: 'Record Employee Check-Out',
  };

  const activeError = clientError || backendError;

  return (
    <div className="fixed inset-0 z-50 bg-slate-900/50 flex items-center justify-center p-4">
      <div className="bg-white rounded-2xl border border-slate-200 max-w-lg w-full shadow-xl overflow-hidden">
        <div className="px-6 py-4 border-b border-slate-200 flex items-center justify-between">
          <div className="flex items-center gap-2.5">
            <div className="w-8 h-8 rounded-lg bg-teal-50 text-teal-600 flex items-center justify-center">
              {mode === 'checkin' || mode === 'checkout' ? (
                <Clock className="w-4 h-4" />
              ) : (
                <CalendarCheck className="w-4 h-4" />
              )}
            </div>
            <h3 className="text-base font-bold text-slate-900">{titleMap[mode]}</h3>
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

        <form onSubmit={handleSubmit} className="p-6 space-y-4">
          {activeError && (
            <div className="p-3 rounded-xl bg-red-50 border border-red-200 text-xs text-red-800">
              {activeError}
            </div>
          )}

          {selectedItem ? (
            <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200 text-sm">
              <p className="font-semibold text-slate-900">
                {selectedItem.employeeName}{' '}
                <span className="font-mono text-xs text-teal-700">
                  ({selectedItem.employeeCode})
                </span>
              </p>
              <p className="text-xs text-slate-500 mt-0.5">
                {selectedItem.departmentName} · {selectedItem.shift} Shift (
                {selectedItem.shift === 'Night' ? '09:00 PM - 06:00 AM' : '09:00 AM - 06:00 PM'}) · Date: {date}
              </p>
              {mode === 'checkout' && selectedItem.checkInTime && (
                <p className="text-xs text-teal-700 font-medium mt-1">
                  Recorded Check-In: {toTimeInputValue(selectedItem.checkInTime)}
                </p>
              )}
            </div>
          ) : (
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">
                  Employee <span className="text-red-500">*</span>
                </label>
                <select
                  value={employeeId}
                  onChange={(e) => setEmployeeId(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
                >
                  <option value="">Select active employee</option>
                  {employees.map((emp) => (
                    <option key={emp.id} value={emp.id}>
                      {emp.employeeCode} — {emp.fullName}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">
                  Date <span className="text-red-500">*</span>
                </label>
                <input
                  type="date"
                  value={date}
                  max={getTodayIsoDate()}
                  onChange={(e) => setDate(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
                />
              </div>
            </div>
          )}

          {(mode === 'mark' || mode === 'edit') && (
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">
                Attendance Status <span className="text-red-500">*</span>
              </label>
              <select
                value={status}
                onChange={(e) => handleStatusChange(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
              >
                {ATTENDANCE_STATUSES.map((st) => (
                  <option key={st} value={st}>
                    {st}
                  </option>
                ))}
              </select>
            </div>
          )}

          {mode === 'checkin' && (
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">
                Check-In Time <span className="text-red-500">*</span>
              </label>
              <input
                type="time"
                value={checkInTime}
                onChange={(e) => setCheckInTime(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
              />
            </div>
          )}

          {mode === 'checkout' && (
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">
                Check-Out Time <span className="text-red-500">*</span>
              </label>
              <input
                type="time"
                value={checkOutTime}
                onChange={(e) => setCheckOutTime(e.target.value)}
                className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
              />
            </div>
          )}

          {(mode === 'mark' || mode === 'edit') && !isStatusWithoutTimes && (
            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">
                  Check-In Time
                </label>
                <input
                  type="time"
                  value={checkInTime}
                  onChange={(e) => setCheckInTime(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
                />
              </div>

              <div>
                <label className="block text-sm font-medium text-slate-700 mb-1">
                  Check-Out Time
                </label>
                <input
                  type="time"
                  value={checkOutTime}
                  onChange={(e) => setCheckOutTime(e.target.value)}
                  className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
                />
              </div>
            </div>
          )}

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Remarks <span className="text-xs text-slate-400">(Optional)</span>
            </label>
            <input
              type="text"
              value={remarks}
              maxLength={250}
              onChange={(e) => setRemarks(e.target.value)}
              placeholder="Optional attendance or correction note..."
              className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
            />
          </div>

          <div className="flex items-center justify-end gap-2.5 pt-2 border-t border-slate-100">
            <button
              type="button"
              onClick={onClose}
              className="px-4 py-2 rounded-lg border border-slate-300 text-slate-700 text-sm font-medium hover:bg-slate-50 cursor-pointer"
            >
              Cancel
            </button>
            <button
              type="submit"
              disabled={isSubmitting}
              className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700 disabled:opacity-60 cursor-pointer"
            >
              {isSubmitting && <Loader2 className="w-4 h-4 animate-spin" />}
              {mode === 'checkin'
                ? 'Confirm Check-In'
                : mode === 'checkout'
                  ? 'Confirm Check-Out'
                  : mode === 'edit'
                    ? 'Save Changes'
                    : 'Save Attendance'}
            </button>
          </div>
        </form>
      </div>
    </div>
  );
}
