import { Navigate, Outlet, Route, Routes } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import LoadingSpinner from '../components/common/LoadingSpinner';
import FrontDeskLayout from '../layouts/FrontDeskLayout';
import HRMSLayout from '../layouts/HRMSLayout';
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

function ProtectedFrontDeskRoute() {
  const { user, loading, isAuthenticated } = useAuth();

  if (loading) {
    return <LoadingSpinner label="Verifying session..." fullScreen />;
  }

  if (!isAuthenticated || user?.role !== 'FrontDesk') {
    return <Navigate to="/login" replace />;
  }

  return <Outlet />;
}

function ProtectedHrmsRoute() {
  const { user, loading, isAuthenticated } = useAuth();

  if (loading) {
    return <LoadingSpinner label="Verifying session..." fullScreen />;
  }

  if (!isAuthenticated || user?.role !== 'Admin') {
    return <Navigate to="/login" replace />;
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

  if (user?.role === 'Admin') {
    return <Navigate to="/hrms/dashboard" replace />;
  }

  return <Navigate to="/frontdesk/dashboard" replace />;
}

export default function AppRoutes() {
  return (
    <Routes>
      <Route path="/login" element={<Login />} />

      <Route element={<ProtectedFrontDeskRoute />}>
        <Route path="/frontdesk" element={<FrontDeskLayout />}>
          <Route index element={<Navigate to="/frontdesk/dashboard" replace />} />
          <Route path="dashboard" element={<Dashboard />} />
          <Route path="register" element={<PatientRegistration />} />
          <Route path="ai-register" element={<AIRegistration />} />
          <Route path="patients" element={<PatientList />} />
          <Route path="patients/:id" element={<PatientDetails />} />
          <Route path="patients/:id/edit" element={<EditPatient />} />
          <Route path="preauthorization" element={<PreAuthorization />} />
        </Route>
      </Route>

      <Route element={<ProtectedHrmsRoute />}>
        <Route path="/hrms" element={<HRMSLayout />}>
          <Route index element={<Navigate to="/hrms/dashboard" replace />} />
          <Route path="dashboard" element={<HRMSDashboard />} />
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
        </Route>
      </Route>

      <Route path="/" element={<RoleHomeRedirect />} />
      <Route path="*" element={<RoleHomeRedirect />} />
    </Routes>
  );
}
