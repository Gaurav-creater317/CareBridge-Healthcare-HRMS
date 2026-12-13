import { useEffect } from 'react';
import { useForm } from 'react-hook-form';
import { Loader2, Save } from 'lucide-react';
import { calculateAgeFromDob } from '../../utils/dateUtils';
import {
  BLOOD_GROUPS,
  EMAIL_REGEX,
  GENDERS,
  validateDob,
  validatePhoneDigits,
} from '../../utils/validationRules';

const EMPTY_DEFAULTS = {
  firstName: '',
  lastName: '',
  dateOfBirth: '',
  gender: '',
  phoneNumber: '',
  email: '',
  address: '',
  city: '',
  state: '',
  postalCode: '',
  bloodGroup: '',
  emergencyContactName: '',
  emergencyContactNumber: '',
};

export default function PatientForm({
  initialValues = null,
  onSubmit,
  isSubmitting = false,
  submitLabel = 'Save Patient',
  onCancel = null,
}) {
  const {
    register,
    handleSubmit,
    watch,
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

  const dobValue = watch('dateOfBirth');
  const calculatedAge = calculateAgeFromDob(dobValue);

  const inputClass = (hasError) =>
    `w-full px-3.5 py-2 rounded-lg border text-sm bg-white focus:outline-none focus:ring-2 transition-colors ${
      hasError
        ? 'border-red-300 focus:ring-red-200 focus:border-red-500'
        : 'border-slate-300 focus:ring-blue-100 focus:border-blue-500'
    }`;

  return (
    <form onSubmit={handleSubmit(onSubmit)} className="space-y-6" noValidate>
      {/* Section 1: Personal Identification */}
      <div className="bg-white border border-slate-200 rounded-xl p-5 sm:p-6 shadow-xs">
        <h3 className="text-sm font-semibold uppercase tracking-wider text-blue-700 mb-4">
          Personal Information
        </h3>
        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              First Name <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              placeholder="e.g., Maya"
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
              placeholder="e.g., Lin"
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
              Gender <span className="text-red-500">*</span>
            </label>
            <select
              className={inputClass(errors.gender)}
              {...register('gender', { required: 'Gender is required.' })}
            >
              <option value="">Select gender</option>
              {GENDERS.map((g) => (
                <option key={g} value={g}>
                  {g}
                </option>
              ))}
            </select>
            {errors.gender && (
              <p className="text-xs text-red-600 mt-1">{errors.gender.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Date of Birth <span className="text-red-500">*</span>
            </label>
            <input
              type="date"
              className={inputClass(errors.dateOfBirth)}
              {...register('dateOfBirth', { validate: validateDob })}
            />
            {errors.dateOfBirth && (
              <p className="text-xs text-red-600 mt-1">{errors.dateOfBirth.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Age (Calculated)
            </label>
            <input
              type="text"
              readOnly
              value={calculatedAge !== '' ? `${calculatedAge} years` : ''}
              placeholder="Auto-calculated from DOB"
              className="w-full px-3.5 py-2 rounded-lg border border-slate-200 bg-slate-50 text-sm text-slate-600 cursor-not-allowed"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Blood Group <span className="text-xs text-slate-400">(Optional)</span>
            </label>
            <select className={inputClass(errors.bloodGroup)} {...register('bloodGroup')}>
              <option value="">Select blood group</option>
              {BLOOD_GROUPS.map((bg) => (
                <option key={bg} value={bg}>
                  {bg}
                </option>
              ))}
            </select>
          </div>
        </div>
      </div>

      {/* Section 2: Contact & Address */}
      <div className="bg-white border border-slate-200 rounded-xl p-5 sm:p-6 shadow-xs">
        <h3 className="text-sm font-semibold uppercase tracking-wider text-blue-700 mb-4">
          Contact & Address Details
        </h3>
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Phone Number <span className="text-red-500">*</span>
            </label>
            <input
              type="tel"
              placeholder="e.g., 555-0142"
              className={inputClass(errors.phoneNumber)}
              {...register('phoneNumber', { validate: validatePhoneDigits })}
            />
            {errors.phoneNumber && (
              <p className="text-xs text-red-600 mt-1">{errors.phoneNumber.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Email Address <span className="text-red-500">*</span>
            </label>
            <input
              type="email"
              placeholder="e.g., patient@example.com"
              className={inputClass(errors.email)}
              {...register('email', {
                required: 'Email address is required.',
                pattern: {
                  value: EMAIL_REGEX,
                  message: 'Please enter a valid email address.',
                },
              })}
            />
            {errors.email && (
              <p className="text-xs text-red-600 mt-1">{errors.email.message}</p>
            )}
          </div>

          <div className="md:col-span-2">
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Street Address <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              placeholder="e.g., 412 Maple Grove Ave"
              className={inputClass(errors.address)}
              {...register('address', {
                required: 'Address is required.',
                maxLength: { value: 250, message: 'Address cannot exceed 250 characters.' },
              })}
            />
            {errors.address && (
              <p className="text-xs text-red-600 mt-1">{errors.address.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              City <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              placeholder="e.g., Austin"
              className={inputClass(errors.city)}
              {...register('city', { required: 'City is required.' })}
            />
            {errors.city && <p className="text-xs text-red-600 mt-1">{errors.city.message}</p>}
          </div>

          <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">
                State <span className="text-red-500">*</span>
              </label>
              <input
                type="text"
                placeholder="e.g., TX"
                className={inputClass(errors.state)}
                {...register('state', { required: 'State is required.' })}
              />
              {errors.state && (
                <p className="text-xs text-red-600 mt-1">{errors.state.message}</p>
              )}
            </div>

            <div>
              <label className="block text-sm font-medium text-slate-700 mb-1">
                Postal Code <span className="text-red-500">*</span>
              </label>
              <input
                type="text"
                placeholder="e.g., 78701"
                className={inputClass(errors.postalCode)}
                {...register('postalCode', {
                  required: 'Postal code is required.',
                  minLength: { value: 3, message: 'Postal code must be at least 3 characters.' },
                })}
              />
              {errors.postalCode && (
                <p className="text-xs text-red-600 mt-1">{errors.postalCode.message}</p>
              )}
            </div>
          </div>
        </div>
      </div>

      {/* Section 3: Emergency Contact */}
      <div className="bg-white border border-slate-200 rounded-xl p-5 sm:p-6 shadow-xs">
        <h3 className="text-sm font-semibold uppercase tracking-wider text-blue-700 mb-4">
          Emergency Contact
        </h3>
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Emergency Contact Name <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              placeholder="e.g., David Lin"
              className={inputClass(errors.emergencyContactName)}
              {...register('emergencyContactName', {
                required: 'Emergency contact name is required.',
                minLength: { value: 2, message: 'Contact name must be at least 2 characters.' },
              })}
            />
            {errors.emergencyContactName && (
              <p className="text-xs text-red-600 mt-1">{errors.emergencyContactName.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Emergency Contact Number <span className="text-red-500">*</span>
            </label>
            <input
              type="tel"
              placeholder="e.g., 555-0143"
              className={inputClass(errors.emergencyContactNumber)}
              {...register('emergencyContactNumber', { validate: validatePhoneDigits })}
            />
            {errors.emergencyContactNumber && (
              <p className="text-xs text-red-600 mt-1">{errors.emergencyContactNumber.message}</p>
            )}
          </div>
        </div>
      </div>

      {/* Form Actions */}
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
          className="inline-flex items-center gap-2 px-5 py-2.5 rounded-lg bg-blue-600 text-white text-sm font-semibold hover:bg-blue-700 disabled:opacity-60 disabled:cursor-not-allowed transition-colors shadow-xs cursor-pointer"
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
