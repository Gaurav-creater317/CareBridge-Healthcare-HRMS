import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Search,
  UserPlus,
  Eye,
  Pencil,
  Users,
  X,
  Power,
} from 'lucide-react';
import employeeService from '../../services/employeeService';
import { getApiErrorMessage } from '../../services/api';
import useDebounce from '../../hooks/useDebounce';
import useToast from '../../hooks/useToast';
import { formatDate } from '../../utils/dateUtils';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';
import Pagination from '../../components/common/Pagination';
import StatusBadge from '../../components/common/StatusBadge';

const STATUS_OPTIONS = ['Active', 'Inactive', 'OnLeave', 'Resigned'];

export default function EmployeeList() {
  const { showSuccess, showError } = useToast();

  const [employees, setEmployees] = useState([]);
  const [departments, setDepartments] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;

  const [searchInput, setSearchInput] = useState('');
  const debouncedSearch = useDebounce(searchInput, 300);
  const [departmentFilter, setDepartmentFilter] = useState('');
  const [statusFilter, setStatusFilter] = useState('');

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [updatingId, setUpdatingId] = useState(null);

  useEffect(() => {
    employeeService
      .getDepartments()
      .then((data) => setDepartments(data || []))
      .catch(() => {
        showError('Unable to load departments.');
      });
  }, [showError]);

  const fetchEmployees = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await employeeService.getEmployees({
        page,
        pageSize,
        search: debouncedSearch,
        departmentId: departmentFilter,
        status: statusFilter,
      });
      setEmployees(data.items || []);
      setTotalCount(data.totalCount || 0);
      setTotalPages(data.totalPages || 0);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load employee directory.'));
    } finally {
      setLoading(false);
    }
  }, [page, pageSize, debouncedSearch, departmentFilter, statusFilter]);

  useEffect(() => {
    fetchEmployees();
  }, [fetchEmployees]);

  const handleToggleStatus = async (employee) => {
    const isCurrentlyActive = employee.employmentStatus === 'Active';
    const nextStatus = isCurrentlyActive ? 'Inactive' : 'Active';

    setUpdatingId(employee.id);
    try {
      await employeeService.updateEmployeeStatus(employee.id, nextStatus);
      showSuccess(
        `${employee.fullName} (${employee.employeeCode}) marked as ${nextStatus}.`
      );
      await fetchEmployees();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to update employee status.'));
    } finally {
      setUpdatingId(null);
    }
  };

  const hasFilters = Boolean(debouncedSearch || departmentFilter || statusFilter);

  const clearFilters = () => {
    setSearchInput('');
    setDepartmentFilter('');
    setStatusFilter('');
    setPage(1);
  };

  return (
    <div className="space-y-5">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h2 className="text-lg font-bold text-slate-900">Employee Management</h2>
          <p className="text-sm text-slate-500">
            Manage hospital staff records, departments, shift details, and active status.
          </p>
        </div>
        <Link
          to="/hrms/employees/new"
          className="inline-flex items-center gap-2 px-4 py-2.5 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700 transition-colors self-start sm:self-auto"
        >
          <UserPlus className="w-4 h-4" />
          Add Employee
        </Link>
      </div>

      <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs flex flex-col lg:flex-row items-stretch lg:items-center gap-3">
        <div className="relative flex-1">
          <Search className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={searchInput}
            onChange={(e) => {
              setSearchInput(e.target.value);
              setPage(1);
            }}
            placeholder="Search by Employee Code (e.g., E101) or name..."
            className="w-full pl-10 pr-9 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
          />
          {searchInput && (
            <button
              type="button"
              onClick={() => {
                setSearchInput('');
                setPage(1);
              }}
              className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600 cursor-pointer"
              aria-label="Clear search"
            >
              <X className="w-4 h-4" />
            </button>
          )}
        </div>

        <div className="flex flex-col sm:flex-row items-stretch sm:items-center gap-2.5">
          <select
            value={departmentFilter}
            onChange={(e) => {
              setDepartmentFilter(e.target.value);
              setPage(1);
            }}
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
            onChange={(e) => {
              setStatusFilter(e.target.value);
              setPage(1);
            }}
            aria-label="Filter by employment status"
            className="px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
          >
            <option value="">All Statuses</option>
            {STATUS_OPTIONS.map((st) => (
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
              Reset
            </button>
          )}
        </div>
      </div>

      {loading ? (
        <LoadingSpinner label="Loading employee directory..." />
      ) : error ? (
        <ErrorState title="Could not load employees" message={error} onRetry={fetchEmployees} />
      ) : employees.length === 0 ? (
        <EmptyState
          icon={Users}
          title={hasFilters ? 'No matching employees found' : 'No employees added yet'}
          description={
            hasFilters
              ? 'No employee records matched your current search or filter criteria.'
              : 'Click "Add Employee" to register your first hospital staff member.'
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
            ) : (
              <Link
                to="/hrms/employees/new"
                className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700"
              >
                <UserPlus className="w-4 h-4" />
                Add Employee
              </Link>
            )
          }
        />
      ) : (
        <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-5 py-3.5 font-semibold">Code</th>
                  <th className="px-5 py-3.5 font-semibold">Employee</th>
                  <th className="px-5 py-3.5 font-semibold">Department / Role</th>
                  <th className="px-5 py-3.5 font-semibold">Shift</th>
                  <th className="px-5 py-3.5 font-semibold">Monthly Gross</th>
                  <th className="px-5 py-3.5 font-semibold">Joined</th>
                  <th className="px-5 py-3.5 font-semibold">Status</th>
                  <th className="px-5 py-3.5 font-semibold text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {employees.map((emp) => {
                  const isActive = emp.employmentStatus === 'Active';
                  return (
                    <tr key={emp.id} className="hover:bg-slate-50/80 transition-colors">
                      <td className="px-5 py-3.5 font-mono text-xs font-semibold text-teal-700">
                        {emp.employeeCode}
                      </td>
                      <td className="px-5 py-3.5">
                        <p className="font-medium text-slate-900">{emp.fullName}</p>
                        <p className="text-xs text-slate-500">{emp.phone}</p>
                      </td>
                      <td className="px-5 py-3.5">
                        <p className="text-slate-800 font-medium">{emp.departmentName}</p>
                        <p className="text-xs text-slate-500">{emp.designation}</p>
                        <span
                          className={`inline-block mt-1 px-2 py-0.5 rounded-full text-[10px] font-semibold ${
                            emp.userId
                              ? 'bg-emerald-50 text-emerald-700 border border-emerald-200'
                              : 'bg-slate-100 text-slate-600'
                          }`}
                        >
                          {emp.userId ? `Login Linked (#${emp.userId})` : 'HR Only'}
                        </span>
                      </td>
                      <td className="px-5 py-3.5 text-slate-600">{emp.shift}</td>
                      <td className="px-5 py-3.5 font-medium text-slate-800">
                        ₹{Number(emp.monthlyGrossSalary).toLocaleString('en-IN')}
                      </td>
                      <td className="px-5 py-3.5 text-slate-500 text-xs">
                        {formatDate(emp.dateOfJoining)}
                      </td>
                      <td className="px-5 py-3.5">
                        <StatusBadge status={emp.employmentStatus} />
                      </td>
                      <td className="px-5 py-3.5 text-right">
                        <div className="inline-flex items-center gap-1">
                          <Link
                            to={`/hrms/employees/${emp.id}`}
                            className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-teal-700 hover:bg-teal-50"
                          >
                            <Eye className="w-3.5 h-3.5" />
                            View
                          </Link>
                          <Link
                            to={`/hrms/employees/${emp.id}/edit`}
                            className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-slate-700 hover:bg-slate-100"
                          >
                            <Pencil className="w-3.5 h-3.5" />
                            Edit
                          </Link>
                          <button
                            type="button"
                            disabled={updatingId === emp.id}
                            onClick={() => handleToggleStatus(emp)}
                            className={`inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium cursor-pointer disabled:opacity-50 ${
                              isActive
                                ? 'text-red-600 hover:bg-red-50'
                                : 'text-emerald-700 hover:bg-emerald-50'
                            }`}
                          >
                            <Power className="w-3.5 h-3.5" />
                            {isActive ? 'Deactivate' : 'Activate'}
                          </button>
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>

          <Pagination
            page={page}
            totalPages={totalPages}
            totalCount={totalCount}
            pageSize={pageSize}
            onPageChange={setPage}
          />
        </div>
      )}
    </div>
  );
}
