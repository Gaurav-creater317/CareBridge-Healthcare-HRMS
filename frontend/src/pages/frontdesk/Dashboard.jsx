import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Users,
  UserPlus,
  Sparkles,
  FileCheck2,
  CalendarCheck,
  Clock,
  ArrowRight,
  Eye,
} from 'lucide-react';
import {
  ResponsiveContainer,
  BarChart,
  Bar,
  XAxis,
  YAxis,
  Tooltip,
  CartesianGrid,
} from 'recharts';
import dashboardService from '../../services/dashboardService';
import { getApiErrorMessage } from '../../services/api';
import { formatDateTime } from '../../utils/dateUtils';
import StatCard from '../../components/common/StatCard';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import ErrorState from '../../components/common/ErrorState';
import EmptyState from '../../components/common/EmptyState';

export default function Dashboard() {
  const [stats, setStats] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const fetchDashboard = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await dashboardService.getFrontDeskStats();
      setStats(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load Front Desk dashboard data.'));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    fetchDashboard();
  }, [fetchDashboard]);

  if (loading) {
    return <LoadingSpinner label="Loading Front Desk statistics..." />;
  }

  if (error) {
    return <ErrorState title="Dashboard Unavailable" message={error} onRetry={fetchDashboard} />;
  }

  const quickActions = [
    {
      title: 'Manual Registration',
      description: 'Register a new patient with full demographic details.',
      to: '/frontdesk/register',
      icon: UserPlus,
      color: 'bg-blue-50 text-blue-600',
    },
    {
      title: 'AI Registration',
      description: 'Upload a patient document to extract and review fields.',
      to: '/frontdesk/ai-register',
      icon: Sparkles,
      color: 'bg-sky-50 text-sky-600',
    },
    {
      title: 'Patient Demographics',
      description: 'Search, view, and update registered patient records.',
      to: '/frontdesk/patients',
      icon: Users,
      color: 'bg-indigo-50 text-indigo-600',
    },
    {
      title: 'Pre-Authorization',
      description: 'Submit and track patient insurance pre-authorization requests.',
      to: '/frontdesk/preauthorization',
      icon: FileCheck2,
      color: 'bg-emerald-50 text-emerald-600',
    },
  ];

  return (
    <div className="space-y-6">
      {/* Statistic Cards */}
      <div className="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-4">
        <StatCard
          title="Total Registered Patients"
          value={stats?.totalRegisteredPatients ?? 0}
          subtitle="Stored in SQL Server"
          icon={Users}
          accent="blue"
        />
        <StatCard
          title="Today's Registrations"
          value={stats?.todaysRegistrations ?? 0}
          subtitle="Registered today (UTC)"
          icon={CalendarCheck}
          accent="sky"
        />
        <StatCard
          title="Pending Pre-Authorizations"
          value={stats?.pendingPreAuthorizations ?? 0}
          subtitle="Awaiting review"
          icon={Clock}
          accent="amber"
        />
        <StatCard
          title="Total Pre-Authorizations"
          value={stats?.totalPreAuthorizations ?? 0}
          subtitle="All submitted requests"
          icon={FileCheck2}
          accent="emerald"
        />
      </div>

      {/* Quick Actions + 7-Day Registration Chart */}
      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className="lg:col-span-2 bg-white border border-slate-200 rounded-xl p-5 shadow-xs">
          <div className="flex items-center justify-between mb-4">
            <div>
              <h2 className="text-base font-semibold text-slate-900">
                7-Day Patient Registrations
              </h2>
              <p className="text-xs text-slate-500">Daily intake volume from SQL Server</p>
            </div>
          </div>
          <div className="h-64 w-full">
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={stats?.weeklyRegistrations || []}>
                <CartesianGrid strokeDasharray="3 3" stroke="#e2e8f0" vertical={false} />
                <XAxis dataKey="dateLabel" tick={{ fontSize: 12, fill: '#64748b' }} />
                <YAxis allowDecimals={false} tick={{ fontSize: 12, fill: '#64748b' }} />
                <Tooltip
                  contentStyle={{
                    borderRadius: '8px',
                    border: '1px solid #e2e8f0',
                    fontSize: '12px',
                  }}
                />
                <Bar dataKey="count" name="Registrations" fill="#2563eb" radius={[6, 6, 0, 0]} />
              </BarChart>
            </ResponsiveContainer>
          </div>
        </div>

        <div className="bg-white border border-slate-200 rounded-xl p-5 shadow-xs flex flex-col">
          <h2 className="text-base font-semibold text-slate-900 mb-1">Quick Actions</h2>
          <p className="text-xs text-slate-500 mb-4">Jump directly to Front Desk workflows</p>
          <div className="space-y-2.5 flex-1">
            {quickActions.map((action) => {
              const Icon = action.icon;
              return (
                <Link
                  key={action.to}
                  to={action.to}
                  className="group flex items-center gap-3 p-3 rounded-xl border border-slate-200 hover:border-blue-300 hover:bg-blue-50/40 transition-colors"
                >
                  <div className={`w-10 h-10 rounded-lg flex items-center justify-center shrink-0 ${action.color}`}>
                    <Icon className="w-5 h-5" />
                  </div>
                  <div className="flex-1 min-w-0">
                    <p className="text-sm font-semibold text-slate-800 group-hover:text-blue-700">
                      {action.title}
                    </p>
                    <p className="text-xs text-slate-500 truncate">{action.description}</p>
                  </div>
                  <ArrowRight className="w-4 h-4 text-slate-400 group-hover:text-blue-600 shrink-0" />
                </Link>
              );
            })}
          </div>
        </div>
      </div>

      {/* Recent Patient Registrations */}
      <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
        <div className="px-5 py-4 border-b border-slate-200 flex items-center justify-between">
          <div>
            <h2 className="text-base font-semibold text-slate-900">Recent Patient Registrations</h2>
            <p className="text-xs text-slate-500">Latest patients added to the registry</p>
          </div>
          <Link
            to="/frontdesk/patients"
            className="text-sm font-medium text-blue-600 hover:text-blue-700 inline-flex items-center gap-1"
          >
            View all
            <ArrowRight className="w-4 h-4" />
          </Link>
        </div>

        {!stats?.recentPatients?.length ? (
          <div className="p-6">
            <EmptyState
              icon={Users}
              title="No registered patients yet"
              description="Register your first patient manually or using AI-assisted document extraction."
            />
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-5 py-3 font-semibold">Patient ID</th>
                  <th className="px-5 py-3 font-semibold">Full Name</th>
                  <th className="px-5 py-3 font-semibold">Age / Gender</th>
                  <th className="px-5 py-3 font-semibold">Phone</th>
                  <th className="px-5 py-3 font-semibold">Registered At</th>
                  <th className="px-5 py-3 font-semibold text-right">Action</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {stats.recentPatients.map((patient) => (
                  <tr key={patient.id} className="hover:bg-slate-50/70">
                    <td className="px-5 py-3.5 font-mono text-xs font-semibold text-blue-700">
                      {patient.patientCode}
                    </td>
                    <td className="px-5 py-3.5 font-medium text-slate-900">{patient.fullName}</td>
                    <td className="px-5 py-3.5 text-slate-600">
                      {patient.age} yrs · {patient.gender}
                    </td>
                    <td className="px-5 py-3.5 text-slate-600">{patient.phoneNumber}</td>
                    <td className="px-5 py-3.5 text-slate-500 text-xs">
                      {formatDateTime(patient.createdAt)}
                    </td>
                    <td className="px-5 py-3.5 text-right">
                      <Link
                        to={`/frontdesk/patients/${patient.id}`}
                        className="inline-flex items-center gap-1 px-2.5 py-1 rounded-lg text-xs font-medium text-blue-600 hover:bg-blue-50"
                      >
                        <Eye className="w-3.5 h-3.5" />
                        Details
                      </Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
