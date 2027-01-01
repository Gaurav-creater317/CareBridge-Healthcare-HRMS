import { useState } from 'react';
import { Outlet, useLocation } from 'react-router-dom';
import Sidebar from '../components/layout/Sidebar';
import Navbar from '../components/layout/Navbar';

const ROUTE_TITLES = [
  { path: '/frontdesk/dashboard', title: 'Front Desk Dashboard' },
  { path: '/frontdesk/register', title: 'Manual Patient Registration' },
  { path: '/frontdesk/ai-register', title: 'AI-Assisted Patient Registration' },
  { path: '/frontdesk/patients', title: 'Patient Demographics' },
  { path: '/frontdesk/appointments', title: 'Appointments Scheduling' },
  { path: '/frontdesk/preauthorization', title: 'Patient Pre-Authorization' },
];

export default function FrontDeskLayout() {
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const location = useLocation();

  const matched = ROUTE_TITLES.find((item) => location.pathname.startsWith(item.path));
  let pageTitle = matched?.title || 'Front Desk Workspace';
  if (location.pathname.includes('/edit')) {
    pageTitle = 'Edit Patient Demographics';
  } else if (/\/frontdesk\/patients\/\d+$/.test(location.pathname)) {
    pageTitle = 'Patient Profile Details';
  }

  return (
    <div className="min-h-screen flex bg-slate-50">
      <Sidebar isOpen={sidebarOpen} onClose={() => setSidebarOpen(false)} />
      <div className="flex-1 flex flex-col min-w-0">
        <Navbar onMenuClick={() => setSidebarOpen(true)} title={pageTitle} />
        <main className="flex-1 p-4 sm:p-6 lg:p-8 max-w-7xl w-full mx-auto">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
