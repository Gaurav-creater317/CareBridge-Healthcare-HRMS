import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { ArrowLeft, UserPlus } from 'lucide-react';
import EmployeeForm from '../../components/forms/EmployeeForm';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import employeeService from '../../services/employeeService';
import identityService from '../../services/identityService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';

export default function AddEmployee() {
  const navigate = useNavigate();
  const { showSuccess, showError } = useToast();

  const [departments, setDepartments] = useState([]);
  const [staffUsers, setStaffUsers] = useState([]);
  const [loadingDeps, setLoadingDeps] = useState(true);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [backendError, setBackendError] = useState('');

  useEffect(() => {
    Promise.all([
      employeeService.getDepartments(),
      identityService.getUsers({ page: 1, pageSize: 50, isActive: true }).catch(() => ({ items: [] })),
    ])
      .then(([deptList, usersPage]) => {
        setDepartments(deptList || []);
        setStaffUsers((usersPage?.items || []).filter((u) => u.role !== 'Patient'));
      })
      .catch((err) => {
        showError(getApiErrorMessage(err, 'Failed to load departments.'));
      })
      .finally(() => setLoadingDeps(false));
  }, [showError]);

  const handleSubmit = async (formData) => {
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
      const created = await employeeService.createEmployee(payload);
      showSuccess(`Employee added successfully! Code: ${created.employeeCode}`);
      navigate(`/hrms/employees/${created.id}`);
    } catch (err) {
      const msg = getApiErrorMessage(err, 'Failed to create employee.');
      setBackendError(msg);
      showError(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  if (loadingDeps) {
    return <LoadingSpinner label="Loading employee form..." />;
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-teal-50 text-teal-600 flex items-center justify-center">
            <UserPlus className="w-5 h-5" />
          </div>
          <div>
            <h2 className="text-lg font-bold text-slate-900">Add New Employee</h2>
            <p className="text-sm text-slate-500">
              Create an employee record in SQL Server (without requiring a user login account).
            </p>
          </div>
        </div>

        <Link
          to="/hrms/employees"
          className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-600 hover:text-teal-700"
        >
          <ArrowLeft className="w-4 h-4" />
          Back to Employees
        </Link>
      </div>

      <EmployeeForm
        departments={departments}
        staffUsers={staffUsers}
        onSubmit={handleSubmit}
        isSubmitting={isSubmitting}
        submitLabel="Create Employee"
        onCancel={() => navigate('/hrms/employees')}
        backendError={backendError}
      />
    </div>
  );
}
