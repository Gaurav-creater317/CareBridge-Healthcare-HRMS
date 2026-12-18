import { useCallback, useEffect, useRef, useState } from 'react';
import {
  CalendarCheck,
  Users,
  CheckCircle2,
  XCircle,
  Clock,
  AlertCircle,
  Search,
  X,
  Plus,
  Download,
  Upload,
  FileSpreadsheet,
  LogIn,
  LogOut,
  Pencil,
} from 'lucide-react';
import attendanceService from '../../services/attendanceService';
import employeeService from '../../services/employeeService';
import { getApiErrorMessage } from '../../services/api';
import { formatDate, getTodayIsoDate } from '../../utils/dateUtils';
import useDebounce from '../../hooks/useDebounce';
import useToast from '../../hooks/useToast';
import StatCard from '../../components/common/StatCard';
import StatusBadge from '../../components/common/StatusBadge';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';
import AttendanceFormModal from '../../components/hrms/AttendanceFormModal';
import MonthlyAttendancePanel from '../../components/hrms/MonthlyAttendancePanel';

const STATUS_FILTER_OPTIONS = ['Present', 'Absent', 'HalfDay', 'PaidLeave', 'NotMarked'];

export default function Attendance() {
  const { showSuccess, showError } = useToast();
  const csvInputRef = useRef(null);

  const [activeTab, setActiveTab] = useState('daily');
  const [selectedDate, setSelectedDate] = useState(getTodayIsoDate());
  const [searchInput, setSearchInput] = useState('');
  const debouncedSearch = useDebounce(searchInput, 300);
  const [departmentFilter, setDepartmentFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');

  const [overview, setOverview] = useState(null);
  const [departments, setDepartments] = useState([]);
  const [activeEmployees, setActiveEmployees] = useState([]);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [csvErrors, setCsvErrors] = useState([]);
  const [importingCsv, setImportingCsv] = useState(false);

  const [modalState, setModalState] = useState(null);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [modalError, setModalError] = useState('');

  useEffect(() => {
    Promise.all([
      employeeService.getDepartments(),
      employeeService.getEmployees({ page: 1, pageSize: 50, status: 'Active' }),
    ])
      .then(([deptData, empData]) => {
        setDepartments(deptData || []);
        setActiveEmployees(empData?.items || []);
      })
      .catch(() => {
        showError('Unable to load departments or active employees.');
      });
  }, [showError]);

  const fetchOverview = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await attendanceService.getDailyOverview({
        date: selectedDate,
        search: debouncedSearch,
        departmentId: departmentFilter,
        status: statusFilter,
      });
      setOverview(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load daily attendance records.'));
    } finally {
      setLoading(false);
    }
  }, [selectedDate, debouncedSearch, departmentFilter, statusFilter]);

  useEffect(() => {
    if (activeTab === 'daily') {
      fetchOverview();
    }
  }, [activeTab, fetchOverview]);

  const openModal = (mode, selectedItem = null) => {
    setModalError('');
    setModalState({ mode, selectedItem });
  };

  const closeModal = () => {
    setModalState(null);
    setModalError('');
  };

  const handleModalSubmit = async (payload) => {
    if (!modalState) return;
    setIsSubmitting(true);
    setModalError('');
    try {
      if (modalState.mode === 'checkin') {
        await attendanceService.checkIn(payload);
        showSuccess('Employee check-in recorded successfully.');
      } else if (modalState.mode === 'checkout') {
        await attendanceService.checkOut(payload);
        showSuccess('Employee check-out recorded and worked hours calculated.');
      } else if (modalState.mode === 'mark') {
        await attendanceService.markAttendance(payload);
        showSuccess('Employee attendance marked successfully.');
      } else if (modalState.mode === 'edit') {
        await attendanceService.updateAttendance(modalState.selectedItem.attendanceId, payload);
        showSuccess('Attendance record updated successfully.');
      }

      closeModal();
      await fetchOverview();
    } catch (err) {
      const msg = getApiErrorMessage(err, 'Failed to save attendance record.');
      setModalError(msg);
      showError(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  const handleDownloadCsvTemplate = () => {
    const sampleEmployee = activeEmployees[0];
    const sampleCode = sampleEmployee?.employeeCode || 'E101';
    const isNightSample = sampleEmployee?.shift === 'Night';
    const sampleIn = isNightSample ? '21:00' : '09:05';
    const sampleOut = isNightSample ? '06:00' : '18:10';
    const csvLines = [
      'EmployeeCode,Date,Status,CheckInTime,CheckOutTime,Remarks',
      `${sampleCode},${selectedDate},Present,${sampleIn},${sampleOut},Regular shift`,
    ];
    const blob = new Blob([csvLines.join('\n')], { type: 'text/csv;charset=utf-8;' });
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.setAttribute('download', 'attendance-import-template.csv');
    document.body.appendChild(link);
    link.click();
    link.remove();
    window.URL.revokeObjectURL(url);
  };

  const handleCsvFileSelected = async (event) => {
    const file = event.target.files?.[0];
    event.target.value = '';
    if (!file) return;

    setImportingCsv(true);
    setCsvErrors([]);
    try {
      const result = await attendanceService.importCsv(file);
      showSuccess(`Imported ${result.importedCount} attendance record(s) into SQL Server.`);
      await fetchOverview();
    } catch (err) {
      const errorList = err?.response?.data?.errors?.CsvFile;
      if (Array.isArray(errorList) && errorList.length > 0) {
        setCsvErrors(errorList);
      }
      showError(getApiErrorMessage(err, 'CSV import failed validation.'));
    } finally {
      setImportingCsv(false);
    }
  };

  const handleExportCsv = async () => {
    try {
      await attendanceService.exportCsv({
        date: selectedDate,
        search: debouncedSearch,
        departmentId: departmentFilter,
        status: statusFilter,
      });
      showSuccess('Attendance CSV exported.');
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to export attendance CSV.'));
    }
  };

  const hasFilters = Boolean(debouncedSearch || departmentFilter || statusFilter);
  const clearFilters = () => {
    setSearchInput('');
    setDepartmentFilter('');
    setStatusFilter('');
  };

  const formatTime = (t) => (t ? String(t).slice(0, 5) : '—');
  const items = overview?.items || [];

  return (
    <div className="space-y-6">
      <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-teal-50 text-teal-600 flex items-center justify-center">
            <CalendarCheck className="w-5 h-5" />
          </div>
          <div>
            <h2 className="text-lg font-bold text-slate-900">Attendance Management</h2>
            <p className="text-sm text-slate-500">
              Monitor daily staff attendance, record check-in/check-out, and inspect monthly summaries.
            </p>
          </div>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={handleDownloadCsvTemplate}
            className="inline-flex items-center gap-1.5 px-3 py-2 rounded-lg border border-slate-300 bg-white text-slate-700 text-xs font-semibold hover:bg-slate-50 cursor-pointer"
          >
            <FileSpreadsheet className="w-4 h-4 text-teal-600" />
            CSV Template
          </button>

          <button
            type="button"
            disabled={importingCsv}
            onClick={() => csvInputRef.current?.click()}
            className="inline-flex items-center gap-1.5 px-3 py-2 rounded-lg border border-slate-300 bg-white text-slate-700 text-xs font-semibold hover:bg-slate-50 disabled:opacity-50 cursor-pointer"
          >
            <Upload className="w-4 h-4 text-teal-600" />
            {importingCsv ? 'Importing...' : 'Import CSV'}
          </button>
          <input
            ref={csvInputRef}
            type="file"
            accept=".csv"
            className="hidden"
            onChange={handleCsvFileSelected}
          />

          <button
            type="button"
            onClick={handleExportCsv}
            className="inline-flex items-center gap-1.5 px-3 py-2 rounded-lg border border-slate-300 bg-white text-slate-700 text-xs font-semibold hover:bg-slate-50 cursor-pointer"
          >
            <Download className="w-4 h-4 text-teal-600" />
            Export CSV
          </button>

          <button
            type="button"
            onClick={() => openModal('mark')}
            className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-teal-600 text-white text-xs font-semibold hover:bg-teal-700 cursor-pointer"
          >
            <Plus className="w-4 h-4" />
            Mark Attendance
          </button>
        </div>
      </div>

      {csvErrors.length > 0 && (
        <div className="p-4 rounded-xl bg-red-50 border border-red-200 text-red-900 text-xs space-y-1.5">
          <div className="flex items-center justify-between">
            <p className="font-semibold text-sm">CSV Import Validation Errors</p>
            <button
              type="button"
              onClick={() => setCsvErrors([])}
              className="text-red-600 hover:text-red-800 cursor-pointer"
            >
              <X className="w-4 h-4" />
            </button>
          </div>
          <ul className="list-disc pl-5 space-y-0.5 max-h-40 overflow-y-auto">
            {csvErrors.map((errLine, idx) => (
              <li key={idx}>{errLine}</li>
            ))}
          </ul>
        </div>
      )}

      <div className="flex items-center gap-2 border-b border-slate-200">
        <button
          type="button"
          onClick={() => setActiveTab('daily')}
          className={`px-4 py-2.5 text-sm font-semibold border-b-2 transition-colors cursor-pointer ${
            activeTab === 'daily'
              ? 'border-teal-600 text-teal-700'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          Daily Attendance
        </button>
        <button
          type="button"
          onClick={() => setActiveTab('monthly')}
          className={`px-4 py-2.5 text-sm font-semibold border-b-2 transition-colors cursor-pointer ${
            activeTab === 'monthly'
              ? 'border-teal-600 text-teal-700'
              : 'border-transparent text-slate-500 hover:text-slate-800'
          }`}
        >
          Monthly Attendance View
        </button>
      </div>

      {activeTab === 'monthly' ? (
        <MonthlyAttendancePanel employees={activeEmployees} />
      ) : (
        <div className="space-y-5">
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-5 gap-4">
            <StatCard
              title="Active Employees"
              value={overview?.totalActiveEmployees ?? 0}
              subtitle="Scheduled staff"
              icon={Users}
              accent="blue"
            />
            <StatCard
              title="Present"
              value={overview?.presentCount ?? 0}
              subtitle={formatDate(selectedDate)}
              icon={CheckCircle2}
              accent="emerald"
            />
            <StatCard
              title="Absent"
              value={overview?.absentCount ?? 0}
              subtitle="Unpaid / LOP"
              icon={XCircle}
              accent="amber"
            />
            <StatCard
              title="Half-Day"
              value={overview?.halfDayCount ?? 0}
              subtitle="Partial shift"
              icon={Clock}
              accent="sky"
            />
            <StatCard
              title="Not Yet Marked"
              value={overview?.notMarkedCount ?? 0}
              subtitle="Pending entry"
              icon={AlertCircle}
              accent="amber"
            />
          </div>

          <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs flex flex-col lg:flex-row items-stretch lg:items-center gap-3">
            <div>
              <input
                type="date"
                value={selectedDate}
                max={getTodayIsoDate()}
                onChange={(e) => setSelectedDate(e.target.value || getTodayIsoDate())}
                aria-label="Attendance date"
                className="w-full lg:w-auto px-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
              />
            </div>

            <div className="relative flex-1">
              <Search className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                value={searchInput}
                onChange={(e) => setSearchInput(e.target.value)}
                placeholder="Search by Employee Code or name..."
                className="w-full pl-10 pr-9 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
              />
              {searchInput && (
                <button
                  type="button"
                  onClick={() => setSearchInput('')}
                  className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600 cursor-pointer"
                  aria-label="Clear search"
                >
                  <X className="w-4 h-4" />
                </button>
              )}
            </div>

            <select
              value={departmentFilter}
              onChange={(e) => setDepartmentFilter(e.target.value)}
              aria-label="Filter by department"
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
              value={statusFilter}
              onChange={(e) => setStatusFilter(e.target.value)}
              aria-label="Filter by attendance status"
              className="px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
            >
              <option value="">All Statuses</option>
              {STATUS_FILTER_OPTIONS.map((st) => (
                <option key={st} value={st}>
                  {st}
                </option>
              ))}
            </select>

            {hasFilters && (
              <button
                type="button"
                onClick={clearFilters}
                className="px-3 py-2 rounded-lg border border-slate-300 text-xs font-semibold text-slate-600 hover:bg-slate-50 cursor-pointer"
              >
                Clear Filters
              </button>
            )}
          </div>

          {loading ? (
            <LoadingSpinner label="Loading daily attendance..." />
          ) : error ? (
            <ErrorState
              title="Could not load attendance"
              message={error}
              onRetry={fetchOverview}
            />
          ) : items.length === 0 ? (
            <EmptyState
              icon={CalendarCheck}
              title={hasFilters ? 'No matching attendance records' : 'No active employees found'}
              description={
                hasFilters
                  ? 'No employees matched your selected search or filter criteria for this date.'
                  : 'Add active employees in Employee Management first to track their daily attendance.'
              }
              action={
                hasFilters ? (
                  <button
                    type="button"
                    onClick={clearFilters}
                    className="px-4 py-2 rounded-lg border border-slate-300 text-sm font-medium text-slate-700 hover:bg-slate-50 cursor-pointer"
                  >
                    Clear Filters
                  </button>
                ) : null
              }
            />
          ) : (
            <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
              <div className="overflow-x-auto">
                <table className="w-full text-left text-sm">
                  <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                    <tr>
                      <th className="px-4 py-3.5 font-semibold">Employee Code</th>
                      <th className="px-4 py-3.5 font-semibold">Employee Name</th>
                      <th className="px-4 py-3.5 font-semibold">Department</th>
                      <th className="px-4 py-3.5 font-semibold">Date</th>
                      <th className="px-4 py-3.5 font-semibold">Check-In</th>
                      <th className="px-4 py-3.5 font-semibold">Check-Out</th>
                      <th className="px-4 py-3.5 font-semibold">Worked Hrs</th>
                      <th className="px-4 py-3.5 font-semibold">Status</th>
                      <th className="px-4 py-3.5 font-semibold">Late</th>
                      <th className="px-4 py-3.5 font-semibold text-right">Actions</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {items.map((item) => {
                      const canCheckIn = !item.attendanceId && item.employmentStatus === 'Active';
                      const canCheckOut =
                        Boolean(item.attendanceId) &&
                        Boolean(item.checkInTime) &&
                        !item.checkOutTime &&
                        item.employmentStatus === 'Active';

                      return (
                        <tr key={item.employeeId} className="hover:bg-slate-50/80 transition-colors">
                          <td className="px-4 py-3.5 font-mono text-xs font-semibold text-teal-700">
                            {item.employeeCode}
                          </td>
                          <td className="px-4 py-3.5 font-medium text-slate-900">
                            {item.employeeName}
                          </td>
                          <td className="px-4 py-3.5 text-slate-600">{item.departmentName}</td>
                          <td className="px-4 py-3.5 text-slate-500 text-xs">
                            {formatDate(item.date)}
                          </td>
                          <td className="px-4 py-3.5 font-mono text-xs text-slate-700">
                            {formatTime(item.checkInTime)}
                          </td>
                          <td className="px-4 py-3.5 font-mono text-xs text-slate-700">
                            {formatTime(item.checkOutTime)}
                          </td>
                          <td className="px-4 py-3.5 font-medium text-slate-800">
                            {item.workedHours > 0 ? `${Number(item.workedHours).toFixed(2)} h` : '—'}
                          </td>
                          <td className="px-4 py-3.5">
                            <StatusBadge status={item.status} />
                          </td>
                          <td className="px-4 py-3.5 text-xs">
                            {item.isLate ? (
                              <span className="px-2 py-0.5 rounded-full bg-amber-50 text-amber-700 border border-amber-200 font-semibold">
                                Late
                              </span>
                            ) : item.attendanceId ? (
                              <span className="text-slate-500">On time</span>
                            ) : (
                              <span className="text-slate-400">—</span>
                            )}
                          </td>
                          <td className="px-4 py-3.5 text-right">
                            <div className="inline-flex items-center gap-1">
                              {canCheckIn && (
                                <button
                                  type="button"
                                  onClick={() => openModal('checkin', item)}
                                  className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-emerald-700 hover:bg-emerald-50 cursor-pointer"
                                >
                                  <LogIn className="w-3.5 h-3.5" />
                                  Check In
                                </button>
                              )}
                              {canCheckOut && (
                                <button
                                  type="button"
                                  onClick={() => openModal('checkout', item)}
                                  className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-sky-700 hover:bg-sky-50 cursor-pointer"
                                >
                                  <LogOut className="w-3.5 h-3.5" />
                                  Check Out
                                </button>
                              )}
                              {!item.attendanceId && item.employmentStatus === 'Active' && (
                                <button
                                  type="button"
                                  onClick={() => openModal('mark', item)}
                                  className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-teal-700 hover:bg-teal-50 cursor-pointer"
                                >
                                  <Plus className="w-3.5 h-3.5" />
                                  Mark
                                </button>
                              )}
                              {item.attendanceId && (
                                <button
                                  type="button"
                                  onClick={() => openModal('edit', item)}
                                  className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-slate-700 hover:bg-slate-100 cursor-pointer"
                                >
                                  <Pencil className="w-3.5 h-3.5" />
                                  Edit
                                </button>
                              )}
                            </div>
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            </div>
          )}
        </div>
      )}

      {modalState && (
        <AttendanceFormModal
          mode={modalState.mode}
          selectedItem={modalState.selectedItem}
          employees={activeEmployees}
          defaultDate={selectedDate}
          onClose={closeModal}
          onSubmit={handleModalSubmit}
          isSubmitting={isSubmitting}
          backendError={modalError}
        />
      )}
    </div>
  );
}
