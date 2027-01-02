import { NavLink, useNavigate } from 'react-router-dom';
import { LayoutDashboard, BrainCircuit, Users, UserPlus, CalendarCheck, CalendarOff, SlidersHorizontal, Wallet, UserCog, Settings, LogOut, HeartPulse, X } from 'lucide-react';
import { useAuth } from '../../context/AuthContext';

const overviewItems = [
  { label: 'Dashboard', to: '/hrms/dashboard', icon: LayoutDashboard, end: true },
  { label: 'Absenteeism ML', to: '/hrms/ml-predictions', icon: BrainCircuit, end: true },
];

const workforceItems = [
  { label: 'Attendance', to: '/hrms/attendance', icon: CalendarCheck, end: true },
  { label: 'Leave Requests', to: '/hrms/leaves', icon: CalendarOff, end: true },
  { label: 'Salary Setup', to: '/hrms/salary-setup', icon: SlidersHorizontal, end: true },
  { label: 'Payroll & Payslips', to: '/hrms/payroll', icon: Wallet, end: false },
];

const directoryItems = [
  { label: 'Employees', to: '/hrms/employees', icon: Users, end: true },
  { label: 'Add Employee', to: '/hrms/employees/new', icon: UserPlus, end: true },
];

const adminItems = [
  { label: 'User Management', to: '/hrms/users', icon: UserCog, end: true },
  { label: 'Practice Settings', to: '/hrms/settings', icon: Settings, end: true },
  { label: 'Healthcare Operations', to: '/care/dashboard', icon: HeartPulse, end: true },
];

export default function HRMSSidebar({ isOpen, onClose }) {
  const { logout } = useAuth();
  const navigate = useNavigate();

  const handleLogout = () => {
    logout();
    navigate('/login');
  };

  const renderLinks = (items) =>
    items.map((item) => {
      const Icon = item.icon;
      return (
        <NavLink
          key={item.to}
          to={item.to}
          end={item.end}
          onClick={onClose}
          className={({ isActive }) =>
            `flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium transition-colors ${
              isActive
                ? 'bg-teal-50 text-teal-700 border border-teal-100'
                : 'text-slate-600 hover:bg-slate-50 hover:text-slate-900'
            }`
          }
        >
          <Icon className="w-4 h-4 shrink-0" />
          <span>{item.label}</span>
        </NavLink>
      );
    });

  return (
    <>
      {isOpen && (
        <div
          className="fixed inset-0 bg-slate-900/40 z-30 lg:hidden"
          onClick={onClose}
        />
      )}

      <aside
        className={`fixed inset-y-0 left-0 z-40 w-64 bg-white border-r border-slate-200 flex flex-col transition-transform duration-200 lg:static lg:translate-x-0 print:hidden ${
          isOpen ? 'translate-x-0' : '-translate-x-full'
        }`}
      >
        <div className="h-16 px-5 flex items-center justify-between border-b border-slate-200">
          <div className="flex items-center gap-2.5">
            <div className="w-9 h-9 rounded-lg bg-teal-600 text-white flex items-center justify-center shadow-xs">
              <HeartPulse className="w-5 h-5" />
            </div>
            <div>
              <p className="text-sm font-bold text-slate-900 leading-tight">CareBridge</p>
              <p className="text-[11px] font-medium text-teal-600 uppercase tracking-wider">
                HRMS Module
              </p>
            </div>
          </div>
          <button
            type="button"
            onClick={onClose}
            className="lg:hidden p-1.5 rounded-lg text-slate-500 hover:bg-slate-100 cursor-pointer"
            aria-label="Close navigation"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        <nav className="flex-1 p-3 space-y-1 overflow-y-auto">
          <p className="px-3 pt-2 pb-1 text-[11px] font-semibold uppercase tracking-wider text-slate-400">
            Overview
          </p>
          {renderLinks(overviewItems)}

          <p className="px-3 pt-4 pb-1 text-[11px] font-semibold uppercase tracking-wider text-slate-400">
            Workforce
          </p>
          {renderLinks(workforceItems)}

          <p className="px-3 pt-4 pb-1 text-[11px] font-semibold uppercase tracking-wider text-slate-400">
            Directory
          </p>
          {renderLinks(directoryItems)}

          <p className="px-3 pt-4 pb-1 text-[11px] font-semibold uppercase tracking-wider text-slate-400">
            Administration
          </p>
          {renderLinks(adminItems)}
        </nav>

        <div className="p-3 border-t border-slate-200">
          <button
            type="button"
            onClick={handleLogout}
            className="w-full flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium text-red-600 hover:bg-red-50 transition-colors cursor-pointer"
          >
            <LogOut className="w-4 h-4 shrink-0" />
            <span>Logout</span>
          </button>
        </div>
      </aside>
    </>
  );
}
