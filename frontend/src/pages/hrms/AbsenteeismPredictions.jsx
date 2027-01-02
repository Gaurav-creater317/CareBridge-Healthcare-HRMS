import { useCallback, useEffect, useState } from 'react';
import {
  Activity,
  AlertTriangle,
  BrainCircuit,
  CheckCircle2,
  Info,
  Loader2,
  RefreshCw,
  ShieldAlert,
  Sparkles,
  Users,
} from 'lucide-react';
import {
  Bar,
  BarChart,
  CartesianGrid,
  Legend,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';
import dashboardService from '../../services/dashboardService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';
import StatCard from '../../components/common/StatCard';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';

const DEPARTMENTS = ['Medical', 'Nursing', 'Pharmacy', 'Laboratory', 'Radiology', 'Admin', 'Support'];
const DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

const INITIAL_PREDICT_FORM = {
  employee_id: 'SIM-001',
  department: 'Nursing',
  historical_attendance_rate: 76,
  previous_absent_days: 5,
  previous_late_arrivals: 4,
  leave_history_count: 3,
  day_of_week: 'Monday',
  month: 1,
  working_days: 24,
  shift: 'Night',
};

export default function AbsenteeismPredictions() {
  const { showError, showSuccess } = useToast();
  const [overview, setOverview] = useState(null);
  const [departmentFilter, setDepartmentFilter] = useState('');
  const [loading, setLoading] = useState(true);
  const [refreshing, setRefreshing] = useState(false);
  const [error, setError] = useState('');

  const [predictForm, setPredictForm] = useState(INITIAL_PREDICT_FORM);
  const [predicting, setPredicting] = useState(false);
  const [predictResult, setPredictResult] = useState(null);

  const loadOverview = useCallback(async (isRefresh = false) => {
    if (isRefresh) {
      setRefreshing(true);
    } else {
      setLoading(true);
    }
    setError('');
    try {
      const data = await dashboardService.getMlAbsenteeismOverview(departmentFilter);
      setOverview(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load absenteeism ML analytics.'));
    } finally {
      setLoading(false);
      setRefreshing(false);
    }
  }, [departmentFilter]);

  useEffect(() => {
    loadOverview(false);
  }, [loadOverview]);

  const handleSinglePredict = async (e) => {
    e.preventDefault();
    setPredicting(true);
    setPredictResult(null);
    try {
      const payload = {
        ...predictForm,
        historical_attendance_rate: Number(predictForm.historical_attendance_rate),
        previous_absent_days: Number(predictForm.previous_absent_days),
        previous_late_arrivals: Number(predictForm.previous_late_arrivals),
        leave_history_count: Number(predictForm.leave_history_count),
        month: Number(predictForm.month),
        working_days: Number(predictForm.working_days),
      };
      const result = await dashboardService.predictEmployeeAbsenteeism(payload);
      setPredictResult(result);
      showSuccess(`Prediction complete: ${result.risk_label}`);
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to execute absenteeism prediction.'));
    } finally {
      setPredicting(false);
    }
  };

  if (loading) {
    return <LoadingSpinner label="Loading Random Forest Absenteeism ML analytics..." />;
  }

  if (error || !overview) {
    return (
      <ErrorState
        title="Absenteeism ML Dashboard Unavailable"
        message={error || 'Unable to load ML overview.'}
        onRetry={() => loadOverview(false)}
      />
    );
  }

  const metrics = overview.metrics;
  const summary = overview.summary;
  const actual = overview.actualAttendanceContext;
  const predictions = overview.predictions || [];
  const cm = metrics?.confusion_matrix;

  const percent = (val) => `${(Number(val || 0) * 100).toFixed(1)}%`;

  return (
    <div className="space-y-6">
      <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-xs flex flex-col md:flex-row md:items-center justify-between gap-4">
        <div className="flex items-start gap-3">
          <div className="w-11 h-11 rounded-xl bg-teal-50 text-teal-700 border border-teal-200 flex items-center justify-center shrink-0">
            <BrainCircuit className="w-6 h-6" />
          </div>
          <div>
            <div className="flex flex-wrap items-center gap-2">
              <h2 className="text-lg font-bold text-slate-900">Employee Absenteeism ML Predictions</h2>
              <span
                className={`px-2.5 py-0.5 rounded-full text-xs font-semibold border ${
                  overview.serviceAvailable
                    ? 'bg-emerald-50 text-emerald-700 border-emerald-200'
                    : 'bg-amber-50 text-amber-800 border-amber-200'
                }`}
              >
                {overview.serviceAvailable ? 'FastAPI ML Active (:5107)' : 'ML Service Offline'}
              </span>
            </div>
            <p className="text-xs text-slate-500 mt-1">{overview.dataSourceNote}</p>
          </div>
        </div>

        <div className="flex items-center gap-2">
          <select
            value={departmentFilter}
            onChange={(e) => setDepartmentFilter(e.target.value)}
            className="px-3 py-2 text-xs font-medium border border-slate-300 rounded-lg bg-white"
          >
            <option value="">All Departments</option>
            {DEPARTMENTS.map((d) => (
              <option key={d} value={d}>{d}</option>
            ))}
          </select>
          <button
            type="button"
            onClick={() => loadOverview(true)}
            disabled={refreshing}
            className="inline-flex items-center gap-1.5 px-3.5 py-2 rounded-lg border border-slate-300 text-xs font-semibold text-slate-700 hover:bg-slate-50 cursor-pointer"
          >
            <RefreshCw className={`w-3.5 h-3.5 ${refreshing ? 'animate-spin' : ''}`} />
            Refresh
          </button>
        </div>
      </div>

      <div className="bg-slate-50 border border-slate-200 rounded-xl p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div className="flex items-center gap-2.5">
          <Info className="w-4 h-4 text-teal-700 shrink-0" />
          <p className="text-xs text-slate-700">
            <strong>Actual SQL Server Attendance ({actual.businessDate}):</strong>{' '}
            {actual.activeEmployees} active staff · {actual.presentToday} present · {actual.lateToday} late ·{' '}
            {actual.absentToday} absent · {actual.onLeaveToday} on leave · {actual.notYetMarkedToday} not yet marked
          </p>
        </div>
        <span className="text-[11px] font-semibold text-slate-500 shrink-0">
          Live SQL Records (Separate from ML)
        </span>
      </div>

      {!overview.serviceAvailable ? (
        <div className="bg-amber-50 border border-amber-200 rounded-2xl p-6 space-y-2">
          <div className="flex items-center gap-2 text-amber-900 font-bold text-sm">
            <AlertTriangle className="w-5 h-5 text-amber-600" />
            <span>Python ML Service is Currently Offline</span>
          </div>
          <p className="text-xs text-amber-800">{overview.statusMessage}</p>
          <p className="text-xs font-mono bg-white/80 border border-amber-200 rounded-lg p-3 text-slate-700">
            cd ml-service ; .\.venv\Scripts\python.exe -m uvicorn app.main:app --host 127.0.0.1 --port 5107
          </p>
        </div>
      ) : (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <StatCard
              title="Employees Evaluated"
              value={summary?.total_evaluated ?? 0}
              subtitle={`Dataset: ${summary?.dataset_source || 'absenteeism_dataset.csv'}`}
              icon={Users}
              accent="blue"
            />
            <StatCard
              title="Predicted High-Risk"
              value={summary?.high_risk_count ?? 0}
              subtitle={`${summary?.high_risk_rate_percent ?? 0}% predicted risk rate`}
              icon={ShieldAlert}
              accent="amber"
            />
            <StatCard
              title="Predicted Low-Risk"
              value={summary?.low_risk_count ?? 0}
              subtitle="Stable attendance pattern"
              icon={CheckCircle2}
              accent="teal"
            />
            <StatCard
              title="Model Accuracy"
              value={percent(metrics?.accuracy)}
              subtitle={`${metrics?.test_sample_count ?? 0} held-out test samples`}
              icon={Activity}
              accent="teal"
            />
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-3 gap-6">
            <div className="lg:col-span-2 bg-white border border-slate-200 rounded-2xl p-5 shadow-xs space-y-4">
              <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-2">
                <div>
                  <h3 className="text-sm font-bold text-slate-900">Department-Wise Absenteeism Risk</h3>
                  <p className="text-xs text-slate-500">
                    Random Forest predicted High Risk vs Low Risk headcount across hospital departments
                  </p>
                </div>
                {summary?.potential_shortage_departments?.length > 0 && (
                  <span className="px-2.5 py-1 rounded-full bg-amber-50 text-amber-800 border border-amber-200 text-[11px] font-semibold">
                    Watchlist: {summary.potential_shortage_departments.join(', ')}
                  </span>
                )}
              </div>

              <div className="h-64">
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart data={summary?.department_breakdown || []}>
                    <CartesianGrid strokeDasharray="3 3" vertical={false} stroke="#e2e8f0" />
                    <XAxis dataKey="department" tick={{ fontSize: 11, fill: '#475569' }} />
                    <YAxis allowDecimals={false} tick={{ fontSize: 11, fill: '#475569' }} />
                    <Tooltip />
                    <Legend wrapperStyle={{ fontSize: 12 }} />
                    <Bar dataKey="high_risk_count" name="High Risk" fill="#f59e0b" radius={[4, 4, 0, 0]} />
                    <Bar dataKey="low_risk_count" name="Low Risk" fill="#0d9488" radius={[4, 4, 0, 0]} />
                  </BarChart>
                </ResponsiveContainer>
              </div>
            </div>

            <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-xs space-y-4">
              <div>
                <h3 className="text-sm font-bold text-slate-900">Evaluation Metrics &amp; Confusion Matrix</h3>
                <p className="text-xs text-slate-500">{metrics?.algorithm}</p>
              </div>

              <div className="grid grid-cols-2 gap-2.5 text-xs">
                <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
                  <p className="text-slate-500">Accuracy</p>
                  <p className="text-lg font-bold text-slate-900">{percent(metrics?.accuracy)}</p>
                </div>
                <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
                  <p className="text-slate-500">Precision</p>
                  <p className="text-lg font-bold text-slate-900">{percent(metrics?.precision)}</p>
                </div>
                <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
                  <p className="text-slate-500">Recall</p>
                  <p className="text-lg font-bold text-slate-900">{percent(metrics?.recall)}</p>
                </div>
                <div className="p-3 rounded-xl bg-slate-50 border border-slate-200">
                  <p className="text-slate-500">F1-Score</p>
                  <p className="text-lg font-bold text-slate-900">{percent(metrics?.f1_score)}</p>
                </div>
              </div>

              {cm && (
                <div>
                  <p className="text-xs font-semibold text-slate-700 mb-2">
                    Test Confusion Matrix ({metrics?.test_sample_count} samples)
                  </p>
                  <div className="grid grid-cols-2 gap-2 text-center text-xs">
                    <div className="p-2.5 rounded-lg bg-emerald-50 border border-emerald-200">
                      <p className="text-[10px] text-emerald-700 font-semibold">True Negative (Low→Low)</p>
                      <p className="text-base font-bold text-emerald-900">{cm.true_negative}</p>
                    </div>
                    <div className="p-2.5 rounded-lg bg-amber-50 border border-amber-200">
                      <p className="text-[10px] text-amber-800 font-semibold">False Positive (Low→High)</p>
                      <p className="text-base font-bold text-amber-900">{cm.false_positive}</p>
                    </div>
                    <div className="p-2.5 rounded-lg bg-rose-50 border border-rose-200">
                      <p className="text-[10px] text-rose-700 font-semibold">False Negative (High→Low)</p>
                      <p className="text-base font-bold text-rose-900">{cm.false_negative}</p>
                    </div>
                    <div className="p-2.5 rounded-lg bg-teal-50 border border-teal-200">
                      <p className="text-[10px] text-teal-700 font-semibold">True Positive (High→High)</p>
                      <p className="text-base font-bold text-teal-900">{cm.true_positive}</p>
                    </div>
                  </div>
                </div>
              )}
            </div>
          </div>

          <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
            <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-xs space-y-4">
              <div className="flex items-center gap-2">
                <Sparkles className="w-4 h-4 text-teal-600" />
                <div>
                  <h3 className="text-sm font-bold text-slate-900">Live Absenteeism Risk Predictor</h3>
                  <p className="text-xs text-slate-500">Test custom employee attendance indicators through HrmsService → FastAPI</p>
                </div>
              </div>

              <form onSubmit={handleSinglePredict} className="grid grid-cols-2 sm:grid-cols-3 gap-3 text-xs">
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Department</label>
                  <select
                    value={predictForm.department}
                    onChange={(e) => setPredictForm({ ...predictForm, department: e.target.value })}
                    className="w-full px-2.5 py-2 border border-slate-300 rounded-lg bg-white"
                  >
                    {DEPARTMENTS.map((d) => <option key={d} value={d}>{d}</option>)}
                  </select>
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Shift</label>
                  <select
                    value={predictForm.shift}
                    onChange={(e) => setPredictForm({ ...predictForm, shift: e.target.value })}
                    className="w-full px-2.5 py-2 border border-slate-300 rounded-lg bg-white"
                  >
                    <option value="Day">Day</option>
                    <option value="Night">Night</option>
                  </select>
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Day of Week</label>
                  <select
                    value={predictForm.day_of_week}
                    onChange={(e) => setPredictForm({ ...predictForm, day_of_week: e.target.value })}
                    className="w-full px-2.5 py-2 border border-slate-300 rounded-lg bg-white"
                  >
                    {DAYS.map((d) => <option key={d} value={d}>{d}</option>)}
                  </select>
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Attendance Rate (%)</label>
                  <input
                    type="number"
                    step="0.5"
                    min="0"
                    max="100"
                    required
                    value={predictForm.historical_attendance_rate}
                    onChange={(e) => setPredictForm({ ...predictForm, historical_attendance_rate: e.target.value })}
                    className="w-full px-2.5 py-2 border border-slate-300 rounded-lg"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Prev. Absent Days</label>
                  <input
                    type="number"
                    min="0"
                    max="31"
                    required
                    value={predictForm.previous_absent_days}
                    onChange={(e) => setPredictForm({ ...predictForm, previous_absent_days: e.target.value })}
                    className="w-full px-2.5 py-2 border border-slate-300 rounded-lg"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Prev. Late Arrivals</label>
                  <input
                    type="number"
                    min="0"
                    max="31"
                    required
                    value={predictForm.previous_late_arrivals}
                    onChange={(e) => setPredictForm({ ...predictForm, previous_late_arrivals: e.target.value })}
                    className="w-full px-2.5 py-2 border border-slate-300 rounded-lg"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Leave History</label>
                  <input
                    type="number"
                    min="0"
                    max="30"
                    required
                    value={predictForm.leave_history_count}
                    onChange={(e) => setPredictForm({ ...predictForm, leave_history_count: e.target.value })}
                    className="w-full px-2.5 py-2 border border-slate-300 rounded-lg"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Month (1-12)</label>
                  <input
                    type="number"
                    min="1"
                    max="12"
                    required
                    value={predictForm.month}
                    onChange={(e) => setPredictForm({ ...predictForm, month: e.target.value })}
                    className="w-full px-2.5 py-2 border border-slate-300 rounded-lg"
                  />
                </div>
                <div>
                  <label className="block font-semibold text-slate-700 mb-1">Working Days</label>
                  <input
                    type="number"
                    min="1"
                    max="31"
                    required
                    value={predictForm.working_days}
                    onChange={(e) => setPredictForm({ ...predictForm, working_days: e.target.value })}
                    className="w-full px-2.5 py-2 border border-slate-300 rounded-lg"
                  />
                </div>

                <div className="col-span-2 sm:col-span-3 flex justify-end pt-1">
                  <button
                    type="submit"
                    disabled={predicting}
                    className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-teal-600 text-white font-semibold hover:bg-teal-700 disabled:opacity-60 cursor-pointer"
                  >
                    {predicting && <Loader2 className="w-4 h-4 animate-spin" />}
                    Predict Absenteeism Risk
                  </button>
                </div>
              </form>

              {predictResult && (
                <div
                  className={`p-4 rounded-xl border text-xs space-y-2 ${
                    predictResult.predicted_absenteeism_risk === 1
                      ? 'bg-amber-50 border-amber-200'
                      : 'bg-emerald-50 border-emerald-200'
                  }`}
                >
                  <div className="flex items-center justify-between font-bold">
                    <span className="text-slate-900">
                      Result: {predictResult.risk_label} ({predictResult.department})
                    </span>
                    <span>
                      High-Risk Prob: {(predictResult.high_risk_probability * 100).toFixed(1)}%
                    </span>
                  </div>
                  <p className="text-slate-700">
                    <strong>Factors:</strong> {predictResult.contributing_factors.join(' · ')}
                  </p>
                </div>
              )}
            </div>

            <div className="bg-white border border-slate-200 rounded-2xl p-5 shadow-xs space-y-4">
              <div>
                <h3 className="text-sm font-bold text-slate-900">Actual vs Predicted Comparison (Test Split)</h3>
                <p className="text-xs text-slate-500">
                  Held-out test samples comparing actual dataset label against model prediction &amp; probability
                </p>
              </div>
              <div className="overflow-x-auto max-h-80 overflow-y-auto">
                <table className="w-full text-left border-collapse text-xs">
                  <thead className="bg-slate-50 text-[11px] uppercase text-slate-500 border-b border-slate-200">
                    <tr>
                      <th className="py-2 px-3">ID</th>
                      <th className="py-2 px-3">Department</th>
                      <th className="py-2 px-3">Actual</th>
                      <th className="py-2 px-3">Predicted</th>
                      <th className="py-2 px-3">Prob</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {(metrics?.actual_vs_predicted_samples || []).map((row) => (
                      <tr key={row.employee_id}>
                        <td className="py-2 px-3 font-mono font-semibold text-slate-700">{row.employee_id}</td>
                        <td className="py-2 px-3">{row.department}</td>
                        <td className="py-2 px-3">{row.actual_label === 1 ? 'High (1)' : 'Low (0)'}</td>
                        <td className="py-2 px-3">
                          <span
                            className={`px-2 py-0.5 rounded-full font-semibold ${
                              row.predicted_label === row.actual_label
                                ? 'bg-emerald-50 text-emerald-700'
                                : 'bg-rose-50 text-rose-700'
                            }`}
                          >
                            {row.predicted_label === 1 ? 'High (1)' : 'Low (0)'}
                          </span>
                        </td>
                        <td className="py-2 px-3 font-mono">{(row.high_risk_probability * 100).toFixed(1)}%</td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>

              <div className="p-3 rounded-xl bg-slate-50 border border-slate-200 space-y-1">
                <p className="text-[11px] font-bold text-slate-800">Synthetic Dataset Limitations</p>
                <ul className="list-disc pl-4 space-y-0.5 text-[11px] text-slate-600">
                  {(metrics?.synthetic_data_limitations || []).map((note) => (
                    <li key={note}>{note}</li>
                  ))}
                </ul>
              </div>
            </div>
          </div>

          <div className="bg-white border border-slate-200 rounded-2xl shadow-xs overflow-hidden">
            <div className="p-4 border-b border-slate-200 flex items-center justify-between">
              <div>
                <h3 className="text-sm font-bold text-slate-900">Evaluated Employee Risk List</h3>
                <p className="text-xs text-slate-500">
                  Showing top {predictions.length} synthetic evaluation profiles ordered by predicted risk probability
                </p>
              </div>
              <span className="text-xs text-slate-500">
                Matched {summary?.predicted_vs_actual_match_count ?? 0} / {summary?.total_evaluated ?? 0}
              </span>
            </div>

            {predictions.length === 0 ? (
              <div className="p-8">
                <EmptyState
                  icon={BrainCircuit}
                  title="No predictions for selected filter"
                  description="Choose All Departments or reset filters to view evaluated employees."
                />
              </div>
            ) : (
              <div className="overflow-x-auto max-h-96 overflow-y-auto">
                <table className="w-full text-left border-collapse text-xs">
                  <thead className="bg-slate-50 text-[11px] uppercase text-slate-500 border-b border-slate-200">
                    <tr>
                      <th className="py-2.5 px-4">Synthetic ID</th>
                      <th className="py-2.5 px-4">Department</th>
                      <th className="py-2.5 px-4">Shift</th>
                      <th className="py-2.5 px-4">Attendance %</th>
                      <th className="py-2.5 px-4">Prev Absences / Lates</th>
                      <th className="py-2.5 px-4">Predicted Risk</th>
                      <th className="py-2.5 px-4 text-right">Probability</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-slate-100">
                    {predictions.slice(0, 25).map((item) => (
                      <tr key={item.employee_id} className="hover:bg-slate-50/70">
                        <td className="py-2.5 px-4 font-mono font-semibold">{item.employee_id}</td>
                        <td className="py-2.5 px-4">{item.department}</td>
                        <td className="py-2.5 px-4">{item.shift}</td>
                        <td className="py-2.5 px-4">{item.historical_attendance_rate.toFixed(1)}%</td>
                        <td className="py-2.5 px-4">{item.previous_absent_days} absent · {item.previous_late_arrivals} late</td>
                        <td className="py-2.5 px-4">
                          <span
                            className={`px-2 py-0.5 rounded-full font-semibold ${
                              item.predicted_risk === 1
                                ? 'bg-amber-50 text-amber-800 border border-amber-200'
                                : 'bg-emerald-50 text-emerald-700 border border-emerald-200'
                            }`}
                          >
                            {item.risk_label}
                          </span>
                        </td>
                        <td className="py-2.5 px-4 text-right font-mono font-semibold">
                          {(item.high_risk_probability * 100).toFixed(1)}%
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </>
      )}
    </div>
  );
}
