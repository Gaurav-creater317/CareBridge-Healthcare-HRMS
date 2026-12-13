import { Navigate, Outlet, Route, Routes } from 'react-router-dom';
import { useAuth } from '../context/AuthContext';
import LoadingSpinner from '../components/common/LoadingSpinner';
import FrontDeskLayout from '../layouts/FrontDeskLayout';
import Login from '../pages/auth/Login';
import Dashboard from '../pages/frontdesk/Dashboard';
import PatientRegistration from '../pages/frontdesk/PatientRegistration';
import AIRegistration from '../pages/frontdesk/AIRegistration';
import PatientList from '../pages/frontdesk/PatientList';
import PatientDetails from '../pages/frontdesk/PatientDetails';
import EditPatient from '../pages/frontdesk/EditPatient';
import PreAuthorization from '../pages/frontdesk/PreAuthorization';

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

      <Route path="/" element={<Navigate to="/frontdesk/dashboard" replace />} />
      <Route path="*" element={<Navigate to="/frontdesk/dashboard" replace />} />
    </Routes>
  );
}
