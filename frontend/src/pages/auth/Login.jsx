import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { useNavigate } from 'react-router-dom';
import { HeartPulse, Lock, User, Loader2, AlertCircle } from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';

export default function Login() {
  const { login } = useAuth();
  const { showSuccess } = useToast();
  const navigate = useNavigate();
  const [serverError, setServerError] = useState('');

  const {
    register,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm({
    defaultValues: {
      usernameOrEmail: '',
      password: '',
    },
  });

  const onSubmit = async (values) => {
    setServerError('');
    try {
      const response = await login(values);
      const role = response?.user?.role;

      if (role === 'FrontDesk') {
        showSuccess(`Welcome back, ${response.user.fullName}`);
        navigate('/frontdesk/dashboard', { replace: true });
        return;
      }

      if (role === 'Admin') {
        showSuccess(`Welcome back, ${response.user.fullName}`);
        navigate('/hrms/dashboard', { replace: true });
        return;
      }

      if (['Doctor', 'Nurse', 'BillingStaff'].includes(role)) {
        showSuccess(`Welcome back, ${response.user.fullName}`);
        navigate('/care/dashboard', { replace: true });
        return;
      }

      if (role === 'Patient') {
        showSuccess(`Welcome back, ${response.user.fullName}`);
        navigate('/portal/dashboard', { replace: true });
        return;
      }

      setServerError(`Role "${role}" is not configured for a portal route.`);
    } catch (error) {
      setServerError(getApiErrorMessage(error, 'Invalid username or password.'));
    }
  };

  return (
    <div className="min-h-screen bg-slate-50 flex flex-col justify-center items-center p-4">
      <div className="w-full max-w-md bg-white border border-slate-200 rounded-2xl shadow-sm p-6 sm:p-8">
        <div className="flex flex-col items-center text-center mb-7">
          <div className="w-12 h-12 rounded-xl bg-blue-600 text-white flex items-center justify-center shadow-xs mb-3">
            <HeartPulse className="w-6 h-6" />
          </div>
          <h1 className="text-xl font-bold text-slate-900">CareBridge Healthcare</h1>
          <p className="text-sm text-slate-500 mt-1">Staff Portal Sign In</p>
        </div>

        {serverError && (
          <div className="mb-5 flex items-start gap-2.5 p-3.5 rounded-xl bg-red-50 border border-red-200 text-red-800 text-sm">
            <AlertCircle className="w-4 h-4 text-red-600 shrink-0 mt-0.5" />
            <span>{serverError}</span>
          </div>
        )}

        <form onSubmit={handleSubmit(onSubmit)} className="space-y-4" noValidate>
          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1.5">
              Username or Email
            </label>
            <div className="relative">
              <User className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
              <input
                type="text"
                autoComplete="username"
                placeholder="Enter username or email"
                className={`w-full pl-10 pr-3.5 py-2.5 rounded-lg border text-sm focus:outline-none focus:ring-2 ${
                  errors.usernameOrEmail
                    ? 'border-red-300 focus:ring-red-200 focus:border-red-500'
                    : 'border-slate-300 focus:ring-blue-100 focus:border-blue-500'
                }`}
                {...register('usernameOrEmail', {
                  required: 'Username or email is required.',
                })}
              />
            </div>
            {errors.usernameOrEmail && (
              <p className="text-xs text-red-600 mt-1">{errors.usernameOrEmail.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1.5">
              Password
            </label>
            <div className="relative">
              <Lock className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
              <input
                type="password"
                autoComplete="current-password"
                placeholder="Enter password"
                className={`w-full pl-10 pr-3.5 py-2.5 rounded-lg border text-sm focus:outline-none focus:ring-2 ${
                  errors.password
                    ? 'border-red-300 focus:ring-red-200 focus:border-red-500'
                    : 'border-slate-300 focus:ring-blue-100 focus:border-blue-500'
                }`}
                {...register('password', {
                  required: 'Password is required.',
                })}
              />
            </div>
            {errors.password && (
              <p className="text-xs text-red-600 mt-1">{errors.password.message}</p>
            )}
          </div>

          <button
            type="submit"
            disabled={isSubmitting}
            className="w-full mt-2 inline-flex items-center justify-center gap-2 px-4 py-2.5 rounded-lg bg-blue-600 text-white text-sm font-semibold hover:bg-blue-700 disabled:opacity-60 transition-colors cursor-pointer"
          >
            {isSubmitting ? (
              <>
                <Loader2 className="w-4 h-4 animate-spin" />
                Signing in...
              </>
            ) : (
              'Sign In'
            )}
          </button>
        </form>

        <div className="mt-6 pt-5 border-t border-slate-100 text-center">
          <p className="text-xs text-slate-500">
            Role-based access across Admin, Doctor, Nurse, FrontDesk, BillingStaff, and Patient accounts.
          </p>
        </div>
      </div>
    </div>
  );
}
