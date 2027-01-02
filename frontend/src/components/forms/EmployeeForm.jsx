import { useEffect } from 'react';
import { useForm } from 'react-hook-form';
import { Loader2, Save } from 'lucide-react';
import { EMAIL_REGEX, validatePhoneDigits } from '../../utils/validationRules';
import { getTodayIsoDate } from '../../utils/dateUtils';

const SHIFTS = ['Day', 'Night'];
const EMPLOYMENT_STATUSES = ['Active', 'Inactive', 'OnLeave', 'Resigned'];

const EMPTY_DEFAULTS = {
  employeeCode: '',
  firstName: '',
  lastName: '',
  email: '',
  phone: '',
  designation: '',
  departmentId: '',
  shift: 'Day',
  monthlyGrossSalary: '',
  dateOfJoining: getTodayIsoDate(),
  employmentStatus: 'Active',
  userId: '',
};

export default function EmployeeForm({
  initialValues = null,
  departments = [],
  staffUsers = [],
  onSubmit,
  isSubmitting = false,
  submitLabel = 'Save Employee',
  onCancel = null,
  backendError = '',
}) {
  const {
    register,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm({
    defaultValues: initialValues ? { ...EMPTY_DEFAULTS, ...initialValues } : EMPTY_DEFAULTS,
  });

  useEffect(() => {
    if (initialValues) {
      reset({ ...EMPTY_DEFAULTS, ...initialValues });
    }
  }, [initialValues, reset]);

  const inputClass = (hasError) =>
    `w-full px-3.5 py-2 rounded-lg border text-sm bg-white focus:outline-none focus:ring-2 transition-colors ${
      hasError
        ? 'border-red-300 focus:ring-red-200 focus:border-red-500'
        : 'border-slate-300 focus:ring-teal-100 focus:border-teal-600'
    }`;

  return (
    <form onSubmit={handleSubmit(onSubmit)} className="space-y-6" noValidate>
      {backendError && (
        <div className="p-4 rounded-xl bg-red-50 border border-red-200 text-sm text-red-800">
          {backendError}
        </div>
      )}

      <div className="bg-white border border-slate-200 rounded-xl p-5 sm:p-6 shadow-xs">
        <h3 className="text-sm font-semibold uppercase tracking-wider text-teal-700 mb-4">
          Employee Identification &amp; Contact
        </h3>

        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Employee Code <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              placeholder="e.g., E101"
              className={inputClass(errors.employeeCode)}
              {...register('employeeCode', {
                required: 'Employee code is required.',
                minLength: { value: 2, message: 'Employee code must be at least 2 characters.' },
                maxLength: { value: 30, message: 'Employee code cannot exceed 30 characters.' },
              })}
            />
            {errors.employeeCode && (
              <p className="text-xs text-red-600 mt-1">{errors.employeeCode.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              First Name <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              placeholder="e.g., Priya"
              className={inputClass(errors.firstName)}
              {...register('firstName', {
                required: 'First name is required.',
                minLength: { value: 2, message: 'First name must be at least 2 characters.' },
                maxLength: { value: 100, message: 'First name cannot exceed 100 characters.' },
              })}
            />
            {errors.firstName && (
              <p className="text-xs text-red-600 mt-1">{errors.firstName.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Last Name <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              placeholder="e.g., Nair"
              className={inputClass(errors.lastName)}
              {...register('lastName', {
                required: 'Last name is required.',
                minLength: { value: 2, message: 'Last name must be at least 2 characters.' },
                maxLength: { value: 100, message: 'Last name cannot exceed 100 characters.' },
              })}
            />
            {errors.lastName && (
              <p className="text-xs text-red-600 mt-1">{errors.lastName.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Phone Number <span className="text-red-500">*</span>
            </label>
            <input
              type="tel"
              placeholder="e.g., 9876543210"
              className={inputClass(errors.phone)}
              {...register('phone', { validate: validatePhoneDigits })}
            />
            {errors.phone && (
              <p className="text-xs text-red-600 mt-1">{errors.phone.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Email Address <span className="text-xs text-slate-400">(Optional)</span>
            </label>
            <input
              type="email"
              placeholder="e.g., priya.nair@hospital.local"
              className={inputClass(errors.email)}
              {...register('email', {
                validate: (val) =>
                  !val || EMAIL_REGEX.test(val) || 'Please enter a valid email address.',
              })}
            />
            {errors.email && (
              <p className="text-xs text-red-600 mt-1">{errors.email.message}</p>
            )}
          </div>
        </div>
      </div>

      <div className="bg-white border border-slate-200 rounded-xl p-5 sm:p-6 shadow-xs">
        <h3 className="text-sm font-semibold uppercase tracking-wider text-teal-700 mb-4">
          Department, Role &amp; Employment Details
        </h3>

        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Department <span className="text-red-500">*</span>
            </label>
            <select
              className={inputClass(errors.departmentId)}
              {...register('departmentId', { required: 'Department is required.' })}
            >
              <option value="">Select department</option>
              {departments.map((dept) => (
                <option key={dept.id} value={dept.id}>
                  {dept.name}
                </option>
              ))}
            </select>
            {errors.departmentId && (
              <p className="text-xs text-red-600 mt-1">{errors.departmentId.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Designation <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              placeholder="e.g., Head Nurse"
              className={inputClass(errors.designation)}
              {...register('designation', {
                required: 'Designation is required.',
                minLength: { value: 2, message: 'Designation must be at least 2 characters.' },
                maxLength: { value: 100, message: 'Designation cannot exceed 100 characters.' },
              })}
            />
            {errors.designation && (
              <p className="text-xs text-red-600 mt-1">{errors.designation.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Shift <span className="text-red-500">*</span>
            </label>
            <select
              className={inputClass(errors.shift)}
              {...register('shift', { required: 'Shift is required.' })}
            >
              {SHIFTS.map((s) => (
                <option key={s} value={s}>
                  {s}
                </option>
              ))}
            </select>
            {errors.shift && (
              <p className="text-xs text-red-600 mt-1">{errors.shift.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Monthly Gross Salary (₹) <span className="text-red-500">*</span>
            </label>
            <input
              type="number"
              step="0.01"
              min="0.01"
              placeholder="e.g., 52000"
              className={inputClass(errors.monthlyGrossSalary)}
              {...register('monthlyGrossSalary', {
                required: 'Monthly gross salary is required.',
                validate: (val) =>
                  Number(val) > 0 || 'Monthly gross salary must be greater than zero.',
              })}
            />
            {errors.monthlyGrossSalary && (
              <p className="text-xs text-red-600 mt-1">{errors.monthlyGrossSalary.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Date of Joining <span className="text-red-500">*</span>
            </label>
            <input
              type="date"
              className={inputClass(errors.dateOfJoining)}
              {...register('dateOfJoining', { required: 'Date of joining is required.' })}
            />
            {errors.dateOfJoining && (
              <p className="text-xs text-red-600 mt-1">{errors.dateOfJoining.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Employment Status <span className="text-red-500">*</span>
            </label>
            <select
              className={inputClass(errors.employmentStatus)}
              {...register('employmentStatus', { required: 'Employment status is required.' })}
            >
              {EMPLOYMENT_STATUSES.map((st) => (
                <option key={st} value={st}>
                  {st}
                </option>
              ))}
            </select>
            {errors.employmentStatus && (
              <p className="text-xs text-red-600 mt-1">{errors.employmentStatus.message}</p>
            )}
          </div>

          <div className="md:col-span-2 lg:col-span-3">
            <label className="block text-sm font-medium text-slate-700 mb-1">
              System Login Account <span className="text-xs font-normal text-slate-400">(Optional)</span>
            </label>
            <select
              className={inputClass(false)}
              {...register('userId')}
            >
              <option value="">-- None (No system login required) --</option>
              {staffUsers.map((u) => (
                <option key={u.id} value={String(u.id)}>
                  {u.fullName} ({u.username} · {u.role})
                </option>
              ))}
            </select>
          </div>
        </div>
      </div>

      <div className="flex items-center justify-end gap-3">
        {onCancel && (
          <button
            type="button"
            onClick={onCancel}
            className="px-4 py-2.5 rounded-lg border border-slate-300 text-slate-700 text-sm font-medium hover:bg-slate-50 transition-colors cursor-pointer"
          >
            Cancel
          </button>
        )}
        <button
          type="submit"
          disabled={isSubmitting}
          className="inline-flex items-center gap-2 px-5 py-2.5 rounded-lg bg-teal-600 text-white text-sm font-semibold hover:bg-teal-700 disabled:opacity-60 disabled:cursor-not-allowed transition-colors shadow-xs cursor-pointer"
        >
          {isSubmitting ? (
            <>
              <Loader2 className="w-4 h-4 animate-spin" />
              Saving...
            </>
          ) : (
            <>
              <Save className="w-4 h-4" />
              {submitLabel}
            </>
          )}
        </button>
      </div>
    </form>
  );
}
