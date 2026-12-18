import { useCallback, useEffect, useState } from 'react';
import { CalendarDays, Clock, CheckCircle2, XCircle, AlertCircle } from 'lucide-react';
import attendanceService from '../../services/attendanceService';
import { getApiErrorMessage } from '../../services/api';
import { formatDate } from '../../utils/dateUtils';
import StatCard from '../common/StatCard';
import StatusBadge from '../common/StatusBadge';
import LoadingSpinner from '../common/LoadingSpinner';
import EmptyState from '../common/EmptyState';
import ErrorState from '../common/ErrorState';

const MONTHS = [
  { value: 1, label: 'January' },
  { value: 2, label: 'February' },
  { value: 3, label: 'March' },
  { value: 4, label: 'April' },
  { value: 5, label: 'May' },
  { value: 6, label: 'June' },
  { value: 7, label: 'July' },
  { value: 8, label: 'August' },
  { value: 9, label: 'September' },
  { value: 10, label: 'October' },
  { value: 11, label: 'November' },
  { value: 12, label: 'December' },
];

export default function MonthlyAttendancePanel({ employees = [] }) {
  const now = new Date();
  const [selectedEmployeeId, setSelectedEmployeeId] = useState('');
  const [year, setYear] = useState(now.getFullYear());
  const [month, setMonth] = useState(now.getMonth() + 1);

  const [summary, setSummary] = useState(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');

  const fetchSummary = useCallback(async () => {
    if (!selectedEmployeeId) {
      setSummary(null);
      return;
    }

    setLoading(true);
    setError('');
    try {
      const data = await attendanceService.getMonthlySummary({
        employeeId: Number(selectedEmployeeId),
        year: Number(year),
        month: Number(month),
      });
      setSummary(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load monthly attendance summary.'));
    } finally {
      setLoading(false);
    }
  }, [selectedEmployeeId, year, month]);

  useEffect(() => {
    fetchSummary();
  }, [fetchSummary]);

  const currentYear = now.getFullYear();
  const yearOptions = [currentYear - 2, currentYear - 1, currentYear, currentYear + 1];

  const formatTime = (t) => (t ? String(t).slice(0, 5) : '—');

  return (
    <div className="space-y-5">
      <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs grid grid-cols-1 md:grid-cols-3 gap-3">
        <div>
          <label className="block text-xs font-semibold text-slate-500 mb-1">Employee</label>
          <select
            value={selectedEmployeeId}
            onChange={(e) => setSelectedEmployeeId(e.target.value)}
            className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
          >
            <option value="">Select employee</option>
            {employees.map((emp) => (
              <option key={emp.id} value={emp.id}>
                {emp.employeeCode} — {emp.fullName}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label className="block text-xs font-semibold text-slate-500 mb-1">Month</label>
          <select
            value={month}
            onChange={(e) => setMonth(Number(e.target.value))}
            className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
          >
            {MONTHS.map((m) => (
              <option key={m.value} value={m.value}>
                {m.label}
              </option>
            ))}
          </select>
        </div>

        <div>
          <label className="block text-xs font-semibold text-slate-500 mb-1">Year</label>
          <select
            value={year}
            onChange={(e) => setYear(Number(e.target.value))}
            className="w-full px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
          >
            {yearOptions.map((y) => (
              <option key={y} value={y}>
                {y}
              </option>
            ))}
          </select>
        </div>
      </div>

      {!selectedEmployeeId ? (
        <EmptyState
          icon={CalendarDays}
          title="No employee selected"
          description="Select an employee above to view their monthly attendance record and summary."
        />
      ) : loading ? (
        <LoadingSpinner label="Loading monthly attendance..." />
      ) : error ? (
        <ErrorState
          title="Unable to load monthly attendance"
          message={error}
          onRetry={fetchSummary}
        />
      ) : summary ? (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <StatCard
              title="Present Days"
              value={summary.totalPresentDays}
              subtitle={`${summary.totalLateDays} late arrival(s)`}
              icon={CheckCircle2}
              accent="emerald"
            />
            <StatCard
              title="Absent Days"
              value={summary.totalAbsentDays}
              subtitle={`${summary.totalPaidLeaveDays} paid leave day(s)`}
              icon={XCircle}
              accent="blue"
            />
            <StatCard
              title="Half-Day Days"
              value={summary.totalHalfDays}
              subtitle={`Out of ${summary.daysInMonth} days`}
              icon={AlertCircle}
              accent="amber"
            />
            <StatCard
              title="Total Worked Hours"
              value={`${Number(summary.totalWorkedHours).toFixed(2)} h`}
              subtitle={`${summary.employeeCode} · ${summary.shift} Shift`}
              icon={Clock}
              accent="sky"
            />
          </div>

          <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
            <div className="px-5 py-4 border-b border-slate-200 flex flex-col sm:flex-row sm:items-center justify-between gap-2">
              <div>
                <h3 className="text-base font-semibold text-slate-900">
                  {summary.employeeName} ({summary.employeeCode})
                </h3>
                <p className="text-xs text-slate-500">
                  {summary.departmentName} · {MONTHS.find((m) => m.value === summary.month)?.label}{' '}
                  {summary.year}
                </p>
              </div>
            </div>

            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                  <tr>
                    <th className="px-5 py-3 font-semibold">Date</th>
                    <th className="px-5 py-3 font-semibold">Day</th>
                    <th className="px-5 py-3 font-semibold">Status</th>
                    <th className="px-5 py-3 font-semibold">Check-In</th>
                    <th className="px-5 py-3 font-semibold">Check-Out</th>
                    <th className="px-5 py-3 font-semibold">Worked Hours</th>
                    <th className="px-5 py-3 font-semibold">Notes</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {summary.days.map((day) => (
                    <tr
                      key={day.date}
                      className={
                        day.isHoliday
                          ? 'bg-violet-50/40'
                          : day.isWeekend
                            ? 'bg-slate-50/70'
                            : 'hover:bg-slate-50/60'
                      }
                    >
                      <td className="px-5 py-2.5 text-slate-800 font-medium">
                        {formatDate(day.date)}
                      </td>
                      <td className="px-5 py-2.5 text-slate-500 text-xs font-semibold">
                        {day.dayOfWeek}
                      </td>
                      <td className="px-5 py-2.5">
                        <StatusBadge status={day.displayStatus} />
                      </td>
                      <td className="px-5 py-2.5 font-mono text-xs text-slate-700">
                        {formatTime(day.checkInTime)}
                      </td>
                      <td className="px-5 py-2.5 font-mono text-xs text-slate-700">
                        {formatTime(day.checkOutTime)}
                      </td>
                      <td className="px-5 py-2.5 text-slate-700 font-medium">
                        {day.workedHours > 0 ? `${Number(day.workedHours).toFixed(2)} h` : '—'}
                      </td>
                      <td className="px-5 py-2.5 text-xs text-slate-500">
                        {day.isHoliday && day.holidayName ? (
                          <span className="font-medium text-violet-700">{day.holidayName}</span>
                        ) : day.isLate ? (
                          <span className="text-amber-700 font-medium">Late</span>
                        ) : day.isManualOverride ? (
                          <span>Manual override</span>
                        ) : (
                          '—'
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </div>
        </>
      ) : null}
    </div>
  );
}
