import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import {
  ArrowLeft,
  Pencil,
  Power,
  Phone,
  Mail,
  Building2,
  Briefcase,
  Calendar,
  Clock,
  IndianRupee,
  KeyRound,
} from 'lucide-react';
import employeeService from '../../services/employeeService';
import { getApiErrorMessage } from '../../services/api';
import { formatDate, formatDateTime } from '../../utils/dateUtils';
import useToast from '../../hooks/useToast';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import ErrorState from '../../components/common/ErrorState';
import StatusBadge from '../../components/common/StatusBadge';

export default function EmployeeDetails() {
  const { id } = useParams();
  const { showSuccess, showError } = useToast();

  const [employee, setEmployee] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [updatingStatus, setUpdatingStatus] = useState(false);

  const loadEmployee = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await employeeService.getEmployeeById(id);
      setEmployee(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load employee profile.'));
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    loadEmployee();
  }, [loadEmployee]);

  const handleToggleStatus = async () => {
    if (!employee) return;
    const isCurrentlyActive = employee.employmentStatus === 'Active';
    const nextStatus = isCurrentlyActive ? 'Inactive' : 'Active';

    setUpdatingStatus(true);
    try {
      const updated = await employeeService.updateEmployeeStatus(employee.id, nextStatus);
      setEmployee(updated);
      showSuccess(`Employee status changed to ${nextStatus}.`);
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to update employee status.'));
    } finally {
      setUpdatingStatus(false);
    }
  };

  if (loading) {
    return <LoadingSpinner label="Loading employee profile..." />;
  }

  if (error || !employee) {
    return (
      <ErrorState
        title="Employee Not Found"
        message={error || 'Unable to locate this employee record.'}
        onRetry={loadEmployee}
      />
    );
  }

  const isActive = employee.employmentStatus === 'Active';

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <Link
          to="/hrms/employees"
          className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-600 hover:text-teal-700"
        >
          <ArrowLeft className="w-4 h-4" />
          Back to Employees
        </Link>

        <div className="flex flex-wrap items-center gap-2.5">
          <button
            type="button"
            disabled={updatingStatus}
            onClick={handleToggleStatus}
            className={`inline-flex items-center gap-2 px-4 py-2 rounded-lg border text-sm font-semibold transition-colors cursor-pointer disabled:opacity-50 ${
              isActive
                ? 'border-red-200 bg-red-50 text-red-700 hover:bg-red-100'
                : 'border-emerald-200 bg-emerald-50 text-emerald-700 hover:bg-emerald-100'
            }`}
          >
            <Power className="w-4 h-4" />
            {isActive ? 'Deactivate Employee' : 'Activate Employee'}
          </button>

          <Link
            to={`/hrms/employees/${employee.id}/edit`}
            className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700 transition-colors"
          >
            <Pencil className="w-4 h-4" />
            Edit Employee
          </Link>
        </div>
      </div>

      <div className="bg-white border border-slate-200 rounded-xl p-6 shadow-xs">
        <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 pb-5 border-b border-slate-100">
          <div className="flex items-center gap-4">
            <div className="w-14 h-14 rounded-2xl bg-teal-600 text-white text-xl font-bold flex items-center justify-center shrink-0">
              {employee.firstName?.charAt(0)}
              {employee.lastName?.charAt(0)}
            </div>
            <div>
              <div className="flex flex-wrap items-center gap-2.5">
                <h2 className="text-xl font-bold text-slate-900">{employee.fullName}</h2>
                <span className="px-2.5 py-0.5 rounded-full bg-teal-50 text-teal-700 border border-teal-100 font-mono text-xs font-semibold">
                  {employee.employeeCode}
                </span>
                <StatusBadge status={employee.employmentStatus} />
              </div>
              <p className="text-sm text-slate-500 mt-1">
                {employee.designation} · {employee.departmentName}
              </p>
            </div>
          </div>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6 pt-5">
          <div className="space-y-3">
            <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">
              Contact Information
            </h3>
            <div className="flex items-center gap-2.5 text-sm text-slate-700">
              <Phone className="w-4 h-4 text-teal-600 shrink-0" />
              <span>{employee.phone}</span>
            </div>
            <div className="flex items-center gap-2.5 text-sm text-slate-700">
              <Mail className="w-4 h-4 text-teal-600 shrink-0" />
              <span>{employee.email || 'Not provided'}</span>
            </div>
            <div className="flex items-center gap-2.5 text-sm text-slate-700">
              <KeyRound className="w-4 h-4 text-teal-600 shrink-0" />
              <span>
                Login Account:{' '}
                <strong>
                  {employee.hasLoginAccount ? `Linked (User #${employee.userId})` : 'None (No system login)'}
                </strong>
              </span>
            </div>
          </div>

          <div className="space-y-3">
            <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">
              Role &amp; Schedule
            </h3>
            <div className="flex items-center gap-2.5 text-sm text-slate-700">
              <Building2 className="w-4 h-4 text-teal-600 shrink-0" />
              <span>
                Department: <strong>{employee.departmentName}</strong>
              </span>
            </div>
            <div className="flex items-center gap-2.5 text-sm text-slate-700">
              <Briefcase className="w-4 h-4 text-teal-600 shrink-0" />
              <span>
                Designation: <strong>{employee.designation}</strong>
              </span>
            </div>
            <div className="flex items-center gap-2.5 text-sm text-slate-700">
              <Clock className="w-4 h-4 text-teal-600 shrink-0" />
              <span>
                Shift: <strong>{employee.shift}</strong>
              </span>
            </div>
          </div>

          <div className="space-y-3">
            <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">
              Compensation &amp; Dates
            </h3>
            <div className="flex items-center gap-2.5 text-sm text-slate-700">
              <IndianRupee className="w-4 h-4 text-teal-600 shrink-0" />
              <span>
                Monthly Gross:{' '}
                <strong>
                  ₹{Number(employee.monthlyGrossSalary).toLocaleString('en-IN')}
                </strong>
              </span>
            </div>
            <div className="flex items-center gap-2.5 text-sm text-slate-700">
              <Calendar className="w-4 h-4 text-teal-600 shrink-0" />
              <span>
                Date of Joining: <strong>{formatDate(employee.dateOfJoining)}</strong>
              </span>
            </div>
            <p className="text-xs text-slate-400 pt-1">
              Last updated: {formatDateTime(employee.updatedAt)}
            </p>
          </div>
        </div>
      </div>
    </div>
  );
}
