import { useCallback, useEffect, useState } from 'react';
import {
  CheckCircle2,
  IndianRupee,
  Layers,
  Pencil,
  Plus,
  Power,
  Search,
  SlidersHorizontal,
  Users,
  X,
} from 'lucide-react';
import salaryService from '../../services/salaryService';
import employeeService from '../../services/employeeService';
import { getApiErrorMessage } from '../../services/api';
import useDebounce from '../../hooks/useDebounce';
import useToast from '../../hooks/useToast';
import StatCard from '../../components/common/StatCard';
import StatusBadge from '../../components/common/StatusBadge';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';
import SalaryConfigurationPanel from '../../components/hrms/SalaryConfigurationPanel';
import SalaryComponentModal from '../../components/hrms/SalaryComponentModal';
import EmployeeSalaryModal from '../../components/hrms/EmployeeSalaryModal';

export default function SalarySetup() {
  const { showSuccess, showError } = useToast();
  const [activeTab, setActiveTab] = useState('configuration');

  const [config, setConfig] = useState(null);
  const [components, setComponents] = useState([]);
  const [employeeSalaries, setEmployeeSalaries] = useState([]);
  const [departments, setDepartments] = useState([]);

  const [compSearch, setCompSearch] = useState('');
  const debouncedCompSearch = useDebounce(compSearch, 300);
  const [compTypeFilter, setCompTypeFilter] = useState('');
  const [compStatusFilter, setCompStatusFilter] = useState('');

  const [empSearch, setEmpSearch] = useState('');
  const debouncedEmpSearch = useDebounce(empSearch, 300);
  const [empDeptFilter, setEmpDeptFilter] = useState('');

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [savingConfig, setSavingConfig] = useState(false);
  const [configError, setConfigError] = useState('');

  const [componentModal, setComponentModal] = useState(null);
  const [savingComponent, setSavingComponent] = useState(false);
  const [componentError, setComponentError] = useState('');

  const [salaryModalEmployee, setSalaryModalEmployee] = useState(null);
  const [savingEmployeeSalary, setSavingEmployeeSalary] = useState(false);
  const [employeeSalaryError, setEmployeeSalaryError] = useState('');

  const loadConfigurationAndDepts = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [cfgData, deptData, compData, empSalData] = await Promise.all([
        salaryService.getConfiguration(),
        employeeService.getDepartments(),
        salaryService.getComponents(),
        salaryService.getEmployeeSalaries(),
      ]);
      setConfig(cfgData);
      setDepartments(deptData || []);
      setComponents(compData || []);
      setEmployeeSalaries(empSalData || []);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load salary setup data.'));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    loadConfigurationAndDepts();
  }, [loadConfigurationAndDepts]);

  const fetchFilteredComponents = useCallback(async () => {
    try {
      const data = await salaryService.getComponents({
        search: debouncedCompSearch,
        componentType: compTypeFilter,
        isActive: compStatusFilter,
      });
      setComponents(data || []);
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to load salary components.'));
    }
  }, [debouncedCompSearch, compTypeFilter, compStatusFilter, showError]);

  useEffect(() => {
    if (!loading) {
      fetchFilteredComponents();
    }
  }, [fetchFilteredComponents, loading]);

  const fetchFilteredEmployeeSalaries = useCallback(async () => {
    try {
      const data = await salaryService.getEmployeeSalaries({
        search: debouncedEmpSearch,
        departmentId: empDeptFilter,
      });
      setEmployeeSalaries(data || []);
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to load employee salary structures.'));
    }
  }, [debouncedEmpSearch, empDeptFilter, showError]);

  useEffect(() => {
    if (!loading) {
      fetchFilteredEmployeeSalaries();
    }
  }, [fetchFilteredEmployeeSalaries, loading]);

  const handleSaveConfiguration = async (payload) => {
    setSavingConfig(true);
    setConfigError('');
    try {
      const updated = await salaryService.updateConfiguration(payload);
      setConfig(updated);
      showSuccess('Salary configuration saved to SQL Server.');
      await fetchFilteredEmployeeSalaries();
      return true;
    } catch (err) {
      const msg = getApiErrorMessage(err, 'Failed to update salary configuration.');
      setConfigError(msg);
      showError(msg);
      return false;
    } finally {
      setSavingConfig(false);
    }
  };

  const handleSaveComponent = async (payload) => {
    setSavingComponent(true);
    setComponentError('');
    try {
      if (componentModal?.component) {
        await salaryService.updateComponent(componentModal.component.id, payload);
        showSuccess('Salary component updated successfully.');
      } else {
        await salaryService.createComponent(payload);
        showSuccess('Salary component added successfully.');
      }
      setComponentModal(null);
      await fetchFilteredComponents();
    } catch (err) {
      const msg = getApiErrorMessage(err, 'Failed to save salary component.');
      setComponentError(msg);
      showError(msg);
    } finally {
      setSavingComponent(false);
    }
  };

  const handleToggleComponentStatus = async (comp) => {
    const nextActive = !comp.isActive;
    const confirmed = window.confirm(
      `${nextActive ? 'Activate' : 'Deactivate'} salary component "${comp.name}"?`
    );
    if (!confirmed) return;

    try {
      await salaryService.updateComponentStatus(comp.id, nextActive);
      showSuccess(`Component "${comp.name}" ${nextActive ? 'activated' : 'deactivated'}.`);
      await fetchFilteredComponents();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to update component status.'));
    }
  };

  const handleUpdateEmployeeSalary = async (employeeId, monthlyGrossSalary) => {
    setSavingEmployeeSalary(true);
    setEmployeeSalaryError('');
    try {
      await salaryService.updateEmployeeSalary(employeeId, monthlyGrossSalary);
      showSuccess('Employee monthly gross salary updated.');
      setSalaryModalEmployee(null);
      await fetchFilteredEmployeeSalaries();
    } catch (err) {
      const msg = getApiErrorMessage(err, 'Failed to update employee gross salary.');
      setEmployeeSalaryError(msg);
      showError(msg);
    } finally {
      setSavingEmployeeSalary(false);
    }
  };

  const activeComponentsCount = components.filter((c) => c.isActive).length;
  const enabledStatutoryCount = config
    ? [
        config.pfEnabled,
        config.esiEnabled,
        config.professionalTaxEnabled,
        config.tdsEnabled,
      ].filter(Boolean).length
    : 0;

  const hasCompFilters = Boolean(debouncedCompSearch || compTypeFilter || compStatusFilter !== '');
  const hasEmpFilters = Boolean(debouncedEmpSearch || empDeptFilter);

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-teal-50 text-teal-600 flex items-center justify-center">
            <SlidersHorizontal className="w-5 h-5" />
          </div>
          <div>
            <h2 className="text-lg font-bold text-slate-900">Salary Setup &amp; Structure</h2>
            <p className="text-sm text-slate-500">
              Configure earnings percentages, statutory deductions, reusable salary components, and employee gross pay.
            </p>
          </div>
        </div>
      </div>

      {loading ? (
        <LoadingSpinner label="Loading salary setup..." />
      ) : error ? (
        <ErrorState
          title="Unable to load salary setup"
          message={error}
          onRetry={loadConfigurationAndDepts}
        />
      ) : (
        <>
          <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
            <StatCard
              title="Basic / HRA Split"
              value={`${config?.basicPercent ?? 0}% / ${config?.hraPercent ?? 0}%`}
              subtitle={`Special balance: ${config?.specialAllowancePercent ?? 0}%`}
              icon={IndianRupee}
              accent="blue"
            />
            <StatCard
              title="Statutory Rules"
              value={`${enabledStatutoryCount} / 4 Enabled`}
              subtitle="PF, ESI, PT, TDS toggles"
              icon={CheckCircle2}
              accent="emerald"
            />
            <StatCard
              title="Salary Components"
              value={components.length}
              subtitle={`${activeComponentsCount} currently active`}
              icon={Layers}
              accent="sky"
            />
            <StatCard
              title="Staff Salary Profiles"
              value={employeeSalaries.length}
              subtitle={`OT starts > ${config?.otStartsAfterHours ?? 9}h (${config?.otMultiplier ?? 2}x)`}
              icon={Users}
              accent="amber"
            />
          </div>

          <div className="flex flex-wrap items-center gap-2 border-b border-slate-200">
            <button
              type="button"
              onClick={() => setActiveTab('configuration')}
              className={`px-4 py-2.5 text-sm font-semibold border-b-2 transition-colors cursor-pointer ${
                activeTab === 'configuration'
                  ? 'border-teal-600 text-teal-700'
                  : 'border-transparent text-slate-500 hover:text-slate-800'
              }`}
            >
              Salary Configuration
            </button>
            <button
              type="button"
              onClick={() => setActiveTab('components')}
              className={`px-4 py-2.5 text-sm font-semibold border-b-2 transition-colors cursor-pointer ${
                activeTab === 'components'
                  ? 'border-teal-600 text-teal-700'
                  : 'border-transparent text-slate-500 hover:text-slate-800'
              }`}
            >
              Salary Components
            </button>
            <button
              type="button"
              onClick={() => setActiveTab('employees')}
              className={`px-4 py-2.5 text-sm font-semibold border-b-2 transition-colors cursor-pointer ${
                activeTab === 'employees'
                  ? 'border-teal-600 text-teal-700'
                  : 'border-transparent text-slate-500 hover:text-slate-800'
              }`}
            >
              Employee Salary Structure
            </button>
          </div>

          {activeTab === 'configuration' && (
            <SalaryConfigurationPanel
              config={config}
              onSave={handleSaveConfiguration}
              isSaving={savingConfig}
              backendError={configError}
            />
          )}

          {activeTab === 'components' && (
            <div className="space-y-4">
              <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs flex flex-col lg:flex-row lg:items-center gap-3">
                <div className="flex-1 relative">
                  <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
                  <input
                    type="text"
                    value={compSearch}
                    onChange={(e) => setCompSearch(e.target.value)}
                    placeholder="Search component name..."
                    className="w-full pl-9 pr-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
                  />
                </div>

                <select
                  value={compTypeFilter}
                  onChange={(e) => setCompTypeFilter(e.target.value)}
                  className="px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
                >
                  <option value="">All Component Types</option>
                  <option value="Earning">Earning</option>
                  <option value="Deduction">Deduction</option>
                </select>

                <select
                  value={compStatusFilter}
                  onChange={(e) => setCompStatusFilter(e.target.value)}
                  className="px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
                >
                  <option value="">All Statuses</option>
                  <option value="true">Active</option>
                  <option value="false">Inactive</option>
                </select>

                {hasCompFilters && (
                  <button
                    type="button"
                    onClick={() => {
                      setCompSearch('');
                      setCompTypeFilter('');
                      setCompStatusFilter('');
                    }}
                    className="inline-flex items-center gap-1 px-3 py-2 rounded-lg border border-slate-300 text-xs font-medium text-slate-600 hover:bg-slate-50 cursor-pointer"
                  >
                    <X className="w-3.5 h-3.5" />
                    Clear
                  </button>
                )}

                <button
                  type="button"
                  onClick={() => {
                    setComponentError('');
                    setComponentModal({ component: null });
                  }}
                  className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-teal-600 text-white text-xs font-semibold hover:bg-teal-700 cursor-pointer"
                >
                  <Plus className="w-4 h-4" />
                  Add Component
                </button>
              </div>

              {components.length === 0 ? (
                <EmptyState
                  icon={Layers}
                  title={hasCompFilters ? 'No matching components' : 'No custom salary components yet'}
                  description={
                    hasCompFilters
                      ? 'Clear your search or filter to see all configured components.'
                      : 'Click "Add Component" to define additional earnings (e.g. Medical Allowance) or deductions (e.g. Canteen Recovery).'
                  }
                />
              ) : (
                <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
                  <div className="overflow-x-auto">
                    <table className="w-full text-left text-sm">
                      <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                        <tr>
                          <th className="px-4 py-3.5 font-semibold">Component Name</th>
                          <th className="px-4 py-3.5 font-semibold">Component Type</th>
                          <th className="px-4 py-3.5 font-semibold">Calculation Type</th>
                          <th className="px-4 py-3.5 font-semibold">Value</th>
                          <th className="px-4 py-3.5 font-semibold">Status</th>
                          <th className="px-4 py-3.5 font-semibold text-right">Actions</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-slate-100">
                        {components.map((comp) => (
                          <tr key={comp.id} className="hover:bg-slate-50/80 transition-colors">
                            <td className="px-4 py-3.5 font-semibold text-slate-900">{comp.name}</td>
                            <td className="px-4 py-3.5">
                              <StatusBadge status={comp.componentType} />
                            </td>
                            <td className="px-4 py-3.5 text-slate-600">
                              {comp.calculationMode === 'PercentOfGross'
                                ? '% of Monthly Gross'
                                : 'Fixed Monthly Amount'}
                            </td>
                            <td className="px-4 py-3.5 font-mono font-semibold text-slate-800">
                              {comp.calculationMode === 'PercentOfGross'
                                ? `${Number(comp.value).toFixed(2)}%`
                                : `₹${Number(comp.value).toLocaleString('en-IN', { minimumFractionDigits: 2 })}`}
                            </td>
                            <td className="px-4 py-3.5">
                              <StatusBadge status={comp.isActive ? 'Active' : 'Inactive'} />
                            </td>
                            <td className="px-4 py-3.5 text-right whitespace-nowrap">
                              <div className="inline-flex items-center gap-1">
                                <button
                                  type="button"
                                  onClick={() => {
                                    setComponentError('');
                                    setComponentModal({ component: comp });
                                  }}
                                  className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-slate-700 hover:bg-slate-100 cursor-pointer"
                                >
                                  <Pencil className="w-3.5 h-3.5" />
                                  Edit
                                </button>
                                <button
                                  type="button"
                                  onClick={() => handleToggleComponentStatus(comp)}
                                  className={`inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium cursor-pointer ${
                                    comp.isActive
                                      ? 'text-red-700 hover:bg-red-50'
                                      : 'text-emerald-700 hover:bg-emerald-50'
                                  }`}
                                >
                                  <Power className="w-3.5 h-3.5" />
                                  {comp.isActive ? 'Deactivate' : 'Activate'}
                                </button>
                              </div>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>
              )}
            </div>
          )}

          {activeTab === 'employees' && (
            <div className="space-y-4">
              <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs flex flex-col md:flex-row items-stretch md:items-center gap-3">
                <div className="flex-1 relative">
                  <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
                  <input
                    type="text"
                    value={empSearch}
                    onChange={(e) => setEmpSearch(e.target.value)}
                    placeholder="Search employee code or name..."
                    className="w-full pl-9 pr-3 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
                  />
                </div>

                <select
                  value={empDeptFilter}
                  onChange={(e) => setEmpDeptFilter(e.target.value)}
                  className="px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-teal-100 focus:border-teal-600"
                >
                  <option value="">All Departments</option>
                  {departments.map((dept) => (
                    <option key={dept.id} value={dept.id}>
                      {dept.name}
                    </option>
                  ))}
                </select>

                {hasEmpFilters && (
                  <button
                    type="button"
                    onClick={() => {
                      setEmpSearch('');
                      setEmpDeptFilter('');
                    }}
                    className="inline-flex items-center gap-1 px-3 py-2 rounded-lg border border-slate-300 text-xs font-medium text-slate-600 hover:bg-slate-50 cursor-pointer"
                  >
                    <X className="w-3.5 h-3.5" />
                    Clear
                  </button>
                )}
              </div>

              {employeeSalaries.length === 0 ? (
                <EmptyState
                  icon={Users}
                  title="No employees found"
                  description="Adjust your filters or add employees from the Employee Directory."
                />
              ) : (
                <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
                  <div className="overflow-x-auto">
                    <table className="w-full text-left text-sm">
                      <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                        <tr>
                          <th className="px-4 py-3.5 font-semibold">Code</th>
                          <th className="px-4 py-3.5 font-semibold">Employee</th>
                          <th className="px-4 py-3.5 font-semibold">Department</th>
                          <th className="px-4 py-3.5 font-semibold">Shift</th>
                          <th className="px-4 py-3.5 font-semibold">Monthly Gross</th>
                          <th className="px-4 py-3.5 font-semibold">
                            Basic ({config?.basicPercent}%)
                          </th>
                          <th className="px-4 py-3.5 font-semibold">
                            HRA ({config?.hraPercent}%)
                          </th>
                          <th className="px-4 py-3.5 font-semibold">
                            Special ({config?.specialAllowancePercent}%)
                          </th>
                          <th className="px-4 py-3.5 font-semibold">Status</th>
                          <th className="px-4 py-3.5 font-semibold text-right">Action</th>
                        </tr>
                      </thead>
                      <tbody className="divide-y divide-slate-100">
                        {employeeSalaries.map((emp) => (
                          <tr key={emp.employeeId} className="hover:bg-slate-50/80 transition-colors">
                            <td className="px-4 py-3.5 font-mono text-xs font-semibold text-teal-700">
                              {emp.employeeCode}
                            </td>
                            <td className="px-4 py-3.5">
                              <p className="font-medium text-slate-900">{emp.employeeName}</p>
                              <p className="text-xs text-slate-500">{emp.designation}</p>
                            </td>
                            <td className="px-4 py-3.5 text-slate-600">{emp.departmentName}</td>
                            <td className="px-4 py-3.5 text-slate-600">{emp.shift}</td>
                            <td className="px-4 py-3.5 font-semibold text-slate-900">
                              ₹{Number(emp.monthlyGrossSalary).toLocaleString('en-IN')}
                            </td>
                            <td className="px-4 py-3.5 text-slate-700">
                              ₹{Number(emp.basicAmount).toLocaleString('en-IN')}
                            </td>
                            <td className="px-4 py-3.5 text-slate-700">
                              ₹{Number(emp.hraAmount).toLocaleString('en-IN')}
                            </td>
                            <td className="px-4 py-3.5 text-slate-700">
                              ₹{Number(emp.specialAllowanceAmount).toLocaleString('en-IN')}
                            </td>
                            <td className="px-4 py-3.5">
                              <StatusBadge status={emp.employmentStatus} />
                            </td>
                            <td className="px-4 py-3.5 text-right">
                              <button
                                type="button"
                                onClick={() => {
                                  setEmployeeSalaryError('');
                                  setSalaryModalEmployee(emp);
                                }}
                                className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-teal-700 hover:bg-teal-50 cursor-pointer"
                              >
                                <Pencil className="w-3.5 h-3.5" />
                                Edit Gross
                              </button>
                            </td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                </div>
              )}
            </div>
          )}
        </>
      )}

      {componentModal && (
        <SalaryComponentModal
          component={componentModal.component}
          onClose={() => {
            setComponentModal(null);
            setComponentError('');
          }}
          onSubmit={handleSaveComponent}
          isSubmitting={savingComponent}
          backendError={componentError}
        />
      )}

      {salaryModalEmployee && (
        <EmployeeSalaryModal
          employee={salaryModalEmployee}
          config={config}
          onClose={() => {
            setSalaryModalEmployee(null);
            setEmployeeSalaryError('');
          }}
          onSubmit={handleUpdateEmployeeSalary}
          isSubmitting={savingEmployeeSalary}
          backendError={employeeSalaryError}
        />
      )}
    </div>
  );
}
