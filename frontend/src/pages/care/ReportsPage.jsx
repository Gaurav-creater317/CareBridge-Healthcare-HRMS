import { useCallback, useEffect, useState } from 'react';
import { BarChart3, Download } from 'lucide-react';
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';
import { useAuth } from '../../context/AuthContext';
import useToast from '../../hooks/useToast';
import patientService from '../../services/patientService';
import appointmentService from '../../services/appointmentService';
import clinicalService from '../../services/clinicalService';
import billingService from '../../services/billingService';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import ErrorState from '../../components/common/ErrorState';

export default function ReportsPage() {
  const { user } = useAuth();
  const { showSuccess } = useToast();
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [patientMetrics, setPatientMetrics] = useState(null);
  const [apptMetrics, setApptMetrics] = useState(null);
  const [clinicalMetrics, setClinicalMetrics] = useState(null);
  const [billingSummary, setBillingSummary] = useState(null);

  const loadReports = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const tasks = [
        patientService.getMetrics().then(setPatientMetrics),
        billingService.getSummary().then(setBillingSummary),
      ];
      if (user?.role === 'Admin') {
        tasks.push(appointmentService.getMetrics().then(setApptMetrics));
        tasks.push(clinicalService.getEncounterMetrics().then(setClinicalMetrics));
      }
      await Promise.all(tasks);
    } catch (err) {
      setError(err?.response?.data?.message || 'Unable to load practice reports.');
    } finally {
      setLoading(false);
    }
  }, [user?.role]);

  useEffect(() => {
    loadReports();
  }, [loadReports]);

  const handleExportCsv = () => {
    const rows = [
      ['Metric', 'Value'],
      ['Total Patients', patientMetrics?.totalPatients ?? 0],
      ['Active Patients', patientMetrics?.activePatients ?? 0],
      ['FollowUp Patients', patientMetrics?.followUpPatients ?? 0],
      ['Total Appointments', apptMetrics?.totalAppointments ?? 'N/A'],
      ['Signed SOAP Notes', clinicalMetrics?.signedSoapNotes ?? 'N/A'],
      ['Active Prescriptions', clinicalMetrics?.activePrescriptions ?? 'N/A'],
      ['Paid Claims Total ($)', billingSummary?.paidAmount?.toFixed(2) ?? '0.00'],
      ['Outstanding Balance ($)', billingSummary?.outstandingBalance?.toFixed(2) ?? '0.00'],
    ];
    const escapeCell = (value) => `"${String(value ?? '').replace(/"/g, '""')}"`;
    const csv = `\uFEFF${rows.map((r) => r.map(escapeCell).join(',')).join('\r\n')}`;
    const blob = new Blob([csv], { type: 'text/csv;charset=utf-8;' });
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.setAttribute('download', 'carebridge-practice-report.csv');
    document.body.appendChild(link);
    link.click();
    link.remove();
    setTimeout(() => window.URL.revokeObjectURL(url), 1000);
    showSuccess('Downloaded carebridge-practice-report.csv');
  };

  if (loading) return <LoadingSpinner label="Aggregating cross-service reports..." />;
  if (error) return <ErrorState title="Reports Unavailable" message={error} onRetry={loadReports} />;

  const cards = [
    { label: 'Total Patients', value: patientMetrics?.totalPatients ?? 0, foot: `${patientMetrics?.activePatients ?? 0} Active` },
    { label: 'Claims Paid Revenue', value: `$${(billingSummary?.paidAmount ?? 0).toFixed(2)}`, foot: `${billingSummary?.paidCount ?? 0} paid claims` },
    user?.role === 'Admin'
      ? { label: 'Signed SOAP Notes', value: clinicalMetrics?.signedSoapNotes ?? 0, foot: `${clinicalMetrics?.pendingSignatureNotes ?? 0} drafts pending` }
      : { label: 'Outstanding A/R', value: `$${(billingSummary?.outstandingBalance ?? 0).toFixed(2)}`, foot: `${billingSummary?.submittedCount ?? 0} submitted claims` },
    user?.role === 'Admin'
      ? { label: 'Total Appointments', value: apptMetrics?.totalAppointments ?? 0, foot: `${apptMetrics?.todayAppointments ?? 0} today` }
      : { label: 'Pending Pre-Auths', value: billingSummary?.pendingPreAuthorizations ?? 0, foot: `${billingSummary?.totalPreAuthorizations ?? 0} total` },
  ];

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-[#17253b]">Reports</h1>
          <p className="text-sm text-[#718096]">Live operational, clinical, and revenue-cycle metrics across CareBridge microservices.</p>
        </div>
        <button
          type="button"
          onClick={handleExportCsv}
          className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-[#eef4ff] text-[#2458bd] text-sm font-semibold hover:brightness-95 cursor-pointer self-start sm:self-auto"
        >
          <Download className="w-4 h-4" />
          Export Report (CSV)
        </button>
      </div>

      <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
        {cards.map((c) => (
          <div key={c.label} className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
            <div className="flex items-center justify-between text-xs text-[#718096]">
              <span>{c.label}</span>
              <BarChart3 className="w-4 h-4 text-[#2563eb]" />
            </div>
            <p className="text-3xl font-bold text-[#17253b] mt-2">{c.value}</p>
            <p className="text-xs text-[#16845b] mt-1 font-medium">{c.foot}</p>
          </div>
        ))}
      </div>

      {apptMetrics?.weeklyTrend && (
        <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
          <h2 className="text-sm font-bold text-[#17253b] mb-1">7-Day Visit Volume</h2>
          <p className="text-xs text-[#718096] mb-4">Data sourced live from AppointmentService</p>
          <div className="h-56">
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
  );
}
