import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, Pencil } from 'lucide-react';
import EmployeeForm from '../../components/forms/EmployeeForm';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import ErrorState from '../../components/common/ErrorState';
import employeeService from '../../services/employeeService';
import identityService from '../../services/identityService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';

export default function EditEmployee() {
  const { id } = useParams();
  const navigate = useNavigate();
  const { showSuccess, showError } = useToast();

  const [employee, setEmployee] = useState(null);
  const [departments, setDepartments] = useState([]);
  const [staffUsers, setStaffUsers] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [backendError, setBackendError] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);

  const loadData = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [empData, deptData, usersPage] = await Promise.all([
        employeeService.getEmployeeById(id),
        employeeService.getDepartments(),
        identityService.getUsers({ page: 1, pageSize: 50, isActive: true }).catch(() => ({ items: [] })),
      ]);
      setEmployee(empData);
      setDepartments(deptData || []);
      setStaffUsers((usersPage?.items || []).filter((u) => u.role !== 'Patient'));
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load employee details.'));
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    loadData();
  }, [loadData]);

  const handleUpdate = async (formData) => {
    setIsSubmitting(true);
    setBackendError('');
    try {
      const payload = {
        ...formData,
        email: formData.email ? formData.email.trim() : null,
        departmentId: Number(formData.departmentId),
        monthlyGrossSalary: Number(formData.monthlyGrossSalary),
        userId: formData.userId ? Number(formData.userId) : null,
      };
      await employeeService.updateEmployee(id, payload);
      showSuccess('Employee details updated successfully.');
      navigate(`/hrms/employees/${id}`);
    } catch (err) {
      const msg = getApiErrorMessage(err, 'Failed to update employee details.');
      setBackendError(msg);
      showError(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  if (loading) {
    return <LoadingSpinner label="Loading employee record..." />;
  }

  if (error || !employee) {
    return (
      <ErrorState
        title="Unable to Edit Employee"
        message={error || 'Employee not found.'}
        onRetry={loadData}
      />
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-teal-50 text-teal-600 flex items-center justify-center">
            <Pencil className="w-5 h-5" />
          </div>
          <div>
            <h2 className="text-lg font-bold text-slate-900">
              Edit Employee: {employee.fullName}
            </h2>
            <p className="text-xs font-mono text-teal-700">
              Employee Code: {employee.employeeCode}
            </p>
          </div>
        </div>

        <Link
          to={`/hrms/employees/${id}`}
          className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-600 hover:text-teal-700"
        >
          <ArrowLeft className="w-4 h-4" />
          Back to Profile
        </Link>
      </div>

      <EmployeeForm
        initialValues={{
          employeeCode: employee.employeeCode,
          firstName: employee.firstName,
          lastName: employee.lastName,
          email: employee.email || '',
          phone: employee.phone,
          designation: employee.designation,
          departmentId: String(employee.departmentId),
          shift: employee.shift,
          monthlyGrossSalary: String(employee.monthlyGrossSalary),
          dateOfJoining: employee.dateOfJoining,
          employmentStatus: employee.employmentStatus,
          userId: employee.userId ? String(employee.userId) : '',
        }}
        departments={departments}
        staffUsers={staffUsers}
        onSubmit={handleUpdate}
        isSubmitting={isSubmitting}
        submitLabel="Update Employee"
        onCancel={() => navigate(`/hrms/employees/${id}`)}
        backendError={backendError}
      />
    </div>
  );
}
