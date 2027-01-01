import { useState } from 'react';
import { Outlet, useLocation } from 'react-router-dom';
import HRMSSidebar from '../components/layout/HRMSSidebar';
import Navbar from '../components/layout/Navbar';

export default function HRMSLayout() {
  const [sidebarOpen, setSidebarOpen] = useState(false);
  const location = useLocation();

  let pageTitle = 'HRMS Employee Directory';
  if (location.pathname.startsWith('/hrms/dashboard')) {
    pageTitle = 'HRMS Dashboard';
  } else if (location.pathname.startsWith('/hrms/attendance')) {
    pageTitle = 'Attendance Management';
  } else if (location.pathname.startsWith('/hrms/leaves')) {
    pageTitle = 'Leave Requests Management';
  } else if (location.pathname.startsWith('/hrms/salary-setup')) {
    pageTitle = 'Salary Setup & Structure';
  } else if (location.pathname.startsWith('/hrms/payroll')) {
    pageTitle = 'Payroll Management';
  } else if (location.pathname.startsWith('/hrms/payslips')) {
    pageTitle = 'Employee Payslip';
  } else if (location.pathname.startsWith('/hrms/users')) {
    pageTitle = 'User Management & Audit Logs';
  } else if (location.pathname.startsWith('/hrms/settings')) {
    pageTitle = 'Practice Settings';
  } else if (location.pathname === '/hrms/employees/new') {
    pageTitle = 'Add New Employee';
  } else if (location.pathname.includes('/edit')) {
    pageTitle = 'Edit Employee Details';
  } else if (/\/hrms\/employees\/\d+$/.test(location.pathname)) {
    pageTitle = 'Employee Profile Details';
  }

  return (
    <div className="min-h-screen flex bg-slate-50">
      <HRMSSidebar isOpen={sidebarOpen} onClose={() => setSidebarOpen(false)} />
      <div className="flex-1 flex flex-col min-w-0">
        <Navbar onMenuClick={() => setSidebarOpen(true)} title={pageTitle} />
        <main className="flex-1 p-4 sm:p-6 lg:p-8 max-w-7xl w-full mx-auto">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
