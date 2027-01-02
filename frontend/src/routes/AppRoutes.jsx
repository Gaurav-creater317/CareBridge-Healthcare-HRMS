import { Navigate, Outlet, Route, Routes } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import LoadingSpinner from '../components/common/LoadingSpinner';
import FrontDeskLayout from '../layouts/FrontDeskLayout';
import HRMSLayout from '../layouts/HRMSLayout';
import CareWorkspaceLayout from '../layouts/CareWorkspaceLayout';
import Login from '../pages/auth/Login';
import Dashboard from '../pages/frontdesk/Dashboard';
import PatientRegistration from '../pages/frontdesk/PatientRegistration';
import AIRegistration from '../pages/frontdesk/AIRegistration';
import PatientList from '../pages/frontdesk/PatientList';
import PatientDetails from '../pages/frontdesk/PatientDetails';
import EditPatient from '../pages/frontdesk/EditPatient';
import PreAuthorization from '../pages/frontdesk/PreAuthorization';
import EmployeeList from '../pages/hrms/EmployeeList';
import AddEmployee from '../pages/hrms/AddEmployee';
import EditEmployee from '../pages/hrms/EditEmployee';
import EmployeeDetails from '../pages/hrms/EmployeeDetails';
import Attendance from '../pages/hrms/Attendance';
import LeaveRequests from '../pages/hrms/LeaveRequests';
import SalarySetup from '../pages/hrms/SalarySetup';
import Payroll from '../pages/hrms/Payroll';
import PayrollDetails from '../pages/hrms/PayrollDetails';
import PayslipDetails from '../pages/hrms/PayslipDetails';
import HRMSDashboard from '../pages/hrms/HRMSDashboard';
import AbsenteeismPredictions from '../pages/hrms/AbsenteeismPredictions';
import UserManagement from '../pages/hrms/UserManagement';
import PracticeSettings from '../pages/hrms/PracticeSettings';
import CareDashboard from '../pages/care/CareDashboard';
import CarePatientsPage from '../pages/care/CarePatientsPage';
import AppointmentsPage from '../pages/care/AppointmentsPage';
import EncountersPage from '../pages/care/EncountersPage';
import SoapNotesPage from '../pages/care/SoapNotesPage';
import PrescriptionsPage from '../pages/care/PrescriptionsPage';
import ClaimsBillingPage from '../pages/care/ClaimsBillingPage';
import ReportsPage from '../pages/care/ReportsPage';
import PracticeProfileView from '../pages/care/PracticeProfileView';
import {
  PatientPortalDashboard,
  PatientProfilePage,
  PatientAppointmentsPage,
  PatientVisitSummariesPage,
  PatientPrescriptionsPage,
  PatientStatementsPage
} from '../pages/portal/PatientPortalPages';

function getHomePathForRole(role) {
  if (role === 'Admin') return '/hrms/dashboard';
  if (role === 'FrontDesk') return '/frontdesk/dashboard';
  if (['Doctor', 'Nurse', 'BillingStaff'].includes(role)) return '/care/dashboard';
  if (role === 'Patient') return '/portal/dashboard';
  return '/login';
}

function ProtectedRoleRoute({ allowedRoles }) {
  const { user, loading, isAuthenticated } = useAuth();

  if (loading) {
    return <LoadingSpinner label="Verifying session..." fullScreen />;
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }

  if (!allowedRoles.includes(user?.role)) {
    return <Navigate to={getHomePathForRole(user?.role)} replace />;
  }

  return <Outlet />;
}

function RoleHomeRedirect() {
  const { user, loading, isAuthenticated } = useAuth();

  if (loading) {
    return <LoadingSpinner label="Verifying session..." fullScreen />;
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" replace />;
  }

  return <Navigate to={getHomePathForRole(user?.role)} replace />;
}

export default function AppRoutes() {
  return (
    <Routes>
      <Route path="/login" element={<Login />} />

      <Route element={<ProtectedRoleRoute allowedRoles={['FrontDesk']} />}>
        <Route path="/frontdesk" element={<FrontDeskLayout />}>
          <Route index element={<Navigate to="/frontdesk/dashboard" replace />} />
          <Route path="dashboard" element={<Dashboard />} />
          <Route path="register" element={<PatientRegistration />} />
          <Route path="ai-register" element={<AIRegistration />} />
          <Route path="patients" element={<PatientList />} />
          <Route path="patients/:id" element={<PatientDetails />} />
          <Route path="patients/:id/edit" element={<EditPatient />} />
          <Route path="appointments" element={<AppointmentsPage />} />
          <Route path="preauthorization" element={<PreAuthorization />} />
        </Route>
      </Route>

      <Route element={<ProtectedRoleRoute allowedRoles={['Admin']} />}>
        <Route path="/hrms" element={<HRMSLayout />}>
          <Route index element={<Navigate to="/hrms/dashboard" replace />} />
          <Route path="dashboard" element={<HRMSDashboard />} />
          <Route path="ml-predictions" element={<AbsenteeismPredictions />} />
          <Route path="employees" element={<EmployeeList />} />
          <Route path="employees/new" element={<AddEmployee />} />
          <Route path="employees/:id" element={<EmployeeDetails />} />
          <Route path="employees/:id/edit" element={<EditEmployee />} />
          <Route path="attendance" element={<Attendance />} />
          <Route path="leaves" element={<LeaveRequests />} />
          <Route path="salary-setup" element={<SalarySetup />} />
          <Route path="payroll" element={<Payroll />} />
          <Route path="payroll/:id" element={<PayrollDetails />} />
          <Route path="payslips/:id" element={<PayslipDetails />} />
          <Route path="users" element={<UserManagement />} />
          <Route path="settings" element={<PracticeSettings />} />
        </Route>
      </Route>

      <Route element={<ProtectedRoleRoute allowedRoles={['Admin', 'Doctor', 'Nurse', 'BillingStaff']} />}>
        <Route path="/care" element={<CareWorkspaceLayout />}>
          <Route index element={<Navigate to="/care/dashboard" replace />} />
          <Route path="dashboard" element={<CareDashboard />} />
          <Route path="patients" element={<CarePatientsPage />} />

          <Route element={<ProtectedRoleRoute allowedRoles={['Admin', 'Doctor', 'Nurse']} />}>
            <Route path="appointments" element={<AppointmentsPage />} />
            <Route path="encounters" element={<EncountersPage />} />
            <Route path="soap-notes" element={<SoapNotesPage />} />
            <Route path="prescriptions" element={<PrescriptionsPage />} />
          </Route>

          <Route element={<ProtectedRoleRoute allowedRoles={['Admin', 'BillingStaff']} />}>
            <Route path="claims" element={<ClaimsBillingPage />} />
            <Route path="reports" element={<ReportsPage />} />
          </Route>

          <Route element={<ProtectedRoleRoute allowedRoles={['Admin', 'Doctor']} />}>
            <Route path="settings" element={<PracticeProfileView />} />
          </Route>
        </Route>
      </Route>

      <Route element={<ProtectedRoleRoute allowedRoles={['Patient']} />}>
        <Route path="/portal" element={<CareWorkspaceLayout />}>
          <Route index element={<Navigate to="/portal/dashboard" replace />} />
          <Route path="dashboard" element={<PatientPortalDashboard />} />
          <Route path="profile" element={<PatientProfilePage />} />
          <Route path="appointments" element={<PatientAppointmentsPage />} />
          <Route path="visit-summaries" element={<PatientVisitSummariesPage />} />
          <Route path="prescriptions" element={<PatientPrescriptionsPage />} />
          <Route path="statements" element={<PatientStatementsPage />} />
          <Route path="overview" element={<Navigate to="/portal/dashboard" replace />} />
        </Route>
      </Route>

      <Route path="/" element={<RoleHomeRedirect />} />
      <Route path="*" element={<RoleHomeRedirect />} />
    </Routes>
  );
}
