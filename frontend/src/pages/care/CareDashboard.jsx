import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { Activity, CalendarClock, CreditCard, FileText, Pill, Users } from 'lucide-react';
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { useAuth } from '../../context/AuthContext';
import patientService from '../../services/patientService';
import appointmentService from '../../services/appointmentService';
import clinicalService from '../../services/clinicalService';
import billingService from '../../services/billingService';
import dashboardService from '../../services/dashboardService';
import { formatDate } from '../../utils/dateUtils';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import ErrorState from '../../components/common/ErrorState';

export default function CareDashboard() {
  const { user } = useAuth();
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [patientMetrics, setPatientMetrics] = useState(null);
  const [apptMetrics, setApptMetrics] = useState(null);
  const [clinicalMetrics, setClinicalMetrics] = useState(null);
  const [billingSummary, setBillingSummary] = useState(null);
  const [staffingInsights, setStaffingInsights] = useState(null);
  const [recentPatients, setRecentPatients] = useState([]);
  const [schedule, setSchedule] = useState([]);

  const loadDashboard = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const role = user?.role;
      const tasks = [
        patientService.getMetrics().then(setPatientMetrics),
        patientService.getPatients({ page: 1, pageSize: 5 }).then((res) => setRecentPatients(res.items || [])),
      ];

      if (['Admin', 'Doctor', 'Nurse', 'FrontDesk'].includes(role)) {
        tasks.push(appointmentService.getMetrics().then(setApptMetrics));
        tasks.push(
          (role === 'Doctor'
            ? appointmentService.getMyAppointments({ page: 1, pageSize: 5 })
            : appointmentService.getAppointments({ page: 1, pageSize: 5 })
          ).then((res) => setSchedule(res.items || []))
        );
      }

      if (['Admin', 'Doctor', 'Nurse'].includes(role)) {
        tasks.push(clinicalService.getEncounterMetrics().then(setClinicalMetrics));
        tasks.push(dashboardService.getStaffingInsights().then(setStaffingInsights).catch(() => setStaffingInsights(null)));
      }

      if (['Admin', 'BillingStaff'].includes(role)) {
        tasks.push(billingService.getSummary().then(setBillingSummary));
      }

      await Promise.all(tasks);
    } catch (err) {
      setError(err?.response?.data?.message || 'Unable to load dashboard metrics.');
    } finally {
      setLoading(false);
    }
  }, [user?.role]);

  useEffect(() => {
    loadDashboard();
  }, [loadDashboard]);

  if (loading) {
    return <LoadingSpinner label="Loading live practice metrics..." />;
  }

  if (error) {
    return <ErrorState title="Dashboard Unavailable" message={error} onRetry={loadDashboard} />;
  }

  const role = user?.role;
  const statCards =
    role === 'BillingStaff'
      ? [
          { label: 'Submitted Claims', value: billingSummary?.submittedCount ?? 0, foot: `$${(billingSummary?.submittedAmount ?? 0).toFixed(2)} billed`, icon: CreditCard },
          { label: 'Paid Claims', value: billingSummary?.paidCount ?? 0, foot: `$${(billingSummary?.paidAmount ?? 0).toFixed(2)} received`, icon: CreditCard },
          { label: 'Denied Claims', value: billingSummary?.deniedCount ?? 0, foot: `$${(billingSummary?.deniedAmount ?? 0).toFixed(2)} to review`, icon: CreditCard },
          { label: 'Pending Pre-Auths', value: billingSummary?.pendingPreAuthorizations ?? 0, foot: `${billingSummary?.totalPreAuthorizations ?? 0} total pre-auths`, icon: FileText },
        ]
      : role === 'Nurse'
      ? [
          { label: 'Active Patients', value: patientMetrics?.activePatients ?? 0, foot: `${patientMetrics?.totalPatients ?? 0} total registered`, icon: Users },
          { label: "Today's Appointments", value: apptMetrics?.todayAppointments ?? 0, foot: `${apptMetrics?.checkedInToday ?? 0} checked in`, icon: CalendarClock },
          { label: 'Roomed Encounters', value: clinicalMetrics?.roomedEncounters ?? 0, foot: `${clinicalMetrics?.openEncounters ?? 0} open visits`, icon: Activity },
          { label: 'Pending SOAP Signatures', value: clinicalMetrics?.pendingSignatureNotes ?? 0, foot: `${clinicalMetrics?.signedSoapNotes ?? 0} signed`, icon: FileText },
        ]
      : [
          { label: 'Total Patients', value: patientMetrics?.totalPatients ?? 0, foot: `${patientMetrics?.activePatients ?? 0} active · ${patientMetrics?.followUpPatients ?? 0} follow-up`, icon: Users },
          { label: "Today's Appointments", value: apptMetrics?.todayAppointments ?? 0, foot: `${apptMetrics?.scheduledToday ?? 0} remaining`, icon: CalendarClock },
          { label: 'Open Encounters', value: clinicalMetrics?.openEncounters ?? 0, foot: `${clinicalMetrics?.pendingSignatureNotes ?? 0} notes need signing`, icon: Activity },
          role === 'Doctor'
            ? { label: 'Active Prescriptions', value: clinicalMetrics?.activePrescriptions ?? 0, foot: `${clinicalMetrics?.totalPrescriptions ?? 0} total issued`, icon: Pill }
            : { label: 'Outstanding Claims', value: billingSummary?.submittedCount ?? 0, foot: `$${(billingSummary?.outstandingBalance ?? 0).toFixed(2)} open A/R`, icon: CreditCard },
        ];

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h1 className="text-2xl font-bold text-[#17253b]">Welcome, {user?.fullName}</h1>
          <p className="text-sm text-[#718096] mt-0.5">
            Live SQL Server practice activity across {role} workflows.
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          {role !== 'BillingStaff' && (
            <Link
              to="/care/appointments"
              className="px-4 py-2 rounded-lg bg-[#2563eb] text-white text-sm font-semibold hover:brightness-95"
            >
              + New Appointment
            </Link>
          )}
          {role === 'BillingStaff' && (
            <Link
              to="/care/claims"
              className="px-4 py-2 rounded-lg bg-[#2563eb] text-white text-sm font-semibold hover:brightness-95"
            >
              Open Claims & Billing
            </Link>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {statCards.map((card) => {
          const Icon = card.icon;
          return (
            <div key={card.label} className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
              <div className="flex items-center justify-between text-xs font-medium text-[#718096]">
                <span>{card.label}</span>
                <span className="w-8 h-8 rounded-lg bg-[#edf4ff] text-[#2563eb] flex items-center justify-center">
                  <Icon className="w-4 h-4" />
                </span>
              </div>
              <p className="text-3xl font-bold text-[#17253b] mt-2">{card.value}</p>
              <p className="text-xs text-[#16845b] mt-1 font-medium">{card.foot}</p>
            </div>
          );
        })}
      </div>

      <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
        <div className="lg:col-span-2 space-y-6">
          <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
            <div className="flex items-center justify-between mb-4">
              <div>
                <h2 className="text-sm font-bold text-[#17253b]">Recent Patients</h2>
                <p className="text-xs text-[#718096]">Latest records in dbo.Patients</p>
              </div>
              <Link to="/care/patients" className="text-xs font-semibold text-[#2563eb] hover:underline">
                View all →
              </Link>
            </div>
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="text-[10px] uppercase tracking-wider text-[#8491a3] border-b border-[#e5ebf2]">
                    <th className="py-2.5 px-2">Patient</th>
                    <th className="py-2.5 px-2">Patient ID</th>
                    <th className="py-2.5 px-2">DOB</th>
                    <th className="py-2.5 px-2">Status</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#f0f3f7]">
                  {recentPatients.map((p) => (
                    <tr key={p.id}>
                      <td className="py-3 px-2">
                        <p className="font-semibold text-[#17253b]">{p.fullName}</p>
                        <p className="text-[11px] text-[#718096]">{p.primaryInsuranceProvider || 'Self-pay'}</p>
                      </td>
                      <td className="py-3 px-2 font-mono">{p.patientCode}</td>
                      <td className="py-3 px-2">{formatDate(p.dateOfBirth)}</td>
                      <td className="py-3 px-2">
                        <span
                          className={`inline-block px-2.5 py-0.5 rounded-full text-[11px] font-semibold ${
                            p.status === 'Active'
                              ? 'bg-[#e8f7f0] text-[#137a52]'
                              : p.status === 'FollowUp'
                              ? 'bg-[#fff5df] text-[#9a650d]'
                              : 'bg-slate-100 text-slate-600'
                          }`}
                        >
                          {p.status}
                        </span>
                      </td>
                    </tr>
                  ))}
                  {recentPatients.length === 0 && (
                    <tr>
                      <td colSpan={4} className="py-4 text-center text-[#718096]">
                        No patients found.
                      </td>
                    </tr>
                  )}
                </tbody>
              </table>
            </div>
          </div>

          {apptMetrics?.weeklyTrend && (
            <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
              <div className="mb-4">
                <h2 className="text-sm font-bold text-[#17253b]">7-Day Appointment Volume</h2>
                <p className="text-xs text-[#718096]">Scheduled & completed visits from AppointmentService</p>
              </div>
              <div className="h-52">
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart data={apptMetrics.weeklyTrend}>
                    <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#f1f5f9" />
                    <XAxis dataKey="dateLabel" tick={{ fontSize: 11, fill: '#718096' }} />
                    <YAxis allowDecimals={false} tick={{ fontSize: 11, fill: '#718096' }} />
                    <Tooltip />
                    <Bar dataKey="count" fill="#2563eb" radius={[6, 6, 0, 0]} />
                  </BarChart>
                </ResponsiveContainer>
              </div>
            </div>
          )}
        </div>

        <div className="space-y-6">
          {role !== 'BillingStaff' && (
            <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
              <div className="flex items-center justify-between mb-3">
                <div>
                  <h2 className="text-sm font-bold text-[#17253b]">Upcoming Schedule</h2>
                  <p className="text-xs text-[#718096]">Next patient visits</p>
                </div>
                <Link to="/care/appointments" className="text-xs font-semibold text-[#2563eb] hover:underline">
                  Full schedule →
                </Link>
              </div>
              <div className="divide-y divide-[#f0f3f7]">
                {schedule.map((a) => (
                  <div key={a.id} className="py-3 flex items-center justify-between gap-3">
                    <div>
                      <p className="text-xs font-bold text-[#17253b]">{a.patientName}</p>
                      <p className="text-[11px] text-[#718096]">
                        {formatDate(a.appointmentDate)} · {a.startTime.slice(0, 5)} · {a.doctorName}
                      </p>
                    </div>
                    <span className="px-2 py-0.5 rounded bg-[#f2f6fb] text-[10px] font-semibold text-[#58708e]">
                      {a.visitType}
                    </span>
                  </div>
                ))}
                {schedule.length === 0 && (
                  <p className="text-xs text-[#718096] py-4 text-center">No scheduled visits found.</p>
                )}
              </div>
            </div>
          )}

          {billingSummary && (
            <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs space-y-3">
              <div className="flex items-center justify-between">
                <h2 className="text-sm font-bold text-[#17253b]">Claims Snapshot</h2>
                <Link to="/care/claims" className="text-xs font-semibold text-[#2563eb] hover:underline">
                  Review →
                </Link>
              </div>
              <div className="flex justify-between text-xs py-2 border-b border-[#f0f3f7]">
                <span className="text-[#718096]">Submitted ({billingSummary.submittedCount})</span>
                <span className="font-bold">${billingSummary.submittedAmount.toFixed(2)}</span>
              </div>
              <div className="flex justify-between text-xs py-2 border-b border-[#f0f3f7]">
                <span className="text-[#718096]">Paid ({billingSummary.paidCount})</span>
                <span className="font-bold text-[#16845b]">${billingSummary.paidAmount.toFixed(2)}</span>
              </div>
              <div className="flex justify-between text-xs py-2">
                <span className="text-[#718096]">Denied ({billingSummary.deniedCount})</span>
                <span className="font-bold text-[#c24141]">${billingSummary.deniedAmount.toFixed(2)}</span>
              </div>
            </div>
          )}

          {staffingInsights && (
            <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs space-y-3">
              <div className="flex items-center justify-between">
                <div>
                  <h2 className="text-sm font-bold text-[#17253b]">Staffing Risk Insights</h2>
                  <p className="text-[11px] text-[#718096]">Aggregated ML planning summary (no employee PII)</p>
                </div>
                <span
                  className={`px-2 py-0.5 rounded-full text-[10px] font-semibold ${
                    staffingInsights.overallRiskLevel === 'High'
                      ? 'bg-red-50 text-red-700'
                      : staffingInsights.overallRiskLevel === 'Moderate'
                      ? 'bg-amber-50 text-amber-800'
                      : 'bg-emerald-50 text-emerald-700'
                  }`}
                >
                  {staffingInsights.overallRiskLevel} Risk
                </span>
              </div>
              {staffingInsights.serviceAvailable ? (
                <>
                  <div className="flex justify-between text-xs py-1.5 border-b border-[#f0f3f7]">
                    <span className="text-[#718096]">Predicted High-Risk Rate</span>
                    <span className="font-bold text-[#17253b]">{staffingInsights.predictedHighRiskRatePercent}%</span>
                  </div>
                  <div className="flex justify-between text-xs py-1.5 border-b border-[#f0f3f7]">
                    <span className="text-[#718096]">Today&apos;s Active / Present Staff</span>
                    <span className="font-bold text-[#17253b]">
                      {staffingInsights.actualPresentToday} / {staffingInsights.actualActiveEmployees}
                    </span>
                  </div>
                  <div className="space-y-1.5 pt-1">
                    {staffingInsights.departments.slice(0, 4).map((dept) => (
                      <div key={dept.department} className="flex items-center justify-between text-[11px]">
                        <span className="text-[#34445c] font-medium">{dept.department}</span>
                        <span className="text-[#718096]">
                          {dept.highRiskCount}/{dept.totalEmployees} ({dept.staffingRiskLevel})
                        </span>
                      </div>
                    ))}
                  </div>
                </>
              ) : (
                <p className="text-xs text-[#718096]">{staffingInsights.statusMessage}</p>
              )}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
