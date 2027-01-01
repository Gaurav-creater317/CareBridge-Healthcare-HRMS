import { useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import {
  Activity,
  BarChart3,
  Building2,
  CalendarClock,
  ClipboardList,
  CreditCard,
  FileCheck2,
  FileText,
  HeartPulse,
  LayoutDashboard,
  LogOut,
  Menu,
  Pill,
  Settings,
  ShieldCheck,
  Stethoscope,
  UserCheck,
  Users,
  X,
} from 'lucide-react';
import { useAuth } from '../context/AuthContext';

const ROLE_MENUS = {
  Doctor: {
    subtitle: 'Physician Workspace',
    workspace: [
      { label: 'Dashboard', to: '/care/dashboard', icon: LayoutDashboard },
      { label: 'Patients', to: '/care/patients', icon: Users },
      { label: 'Appointments', to: '/care/appointments', icon: CalendarClock },
      { label: 'Encounters', to: '/care/encounters', icon: Activity },
      { label: 'SOAP Notes', to: '/care/soap-notes', icon: FileText },
      { label: 'Prescriptions', to: '/care/prescriptions', icon: Pill },
    ],
    admin: [
      { label: 'Practice Settings', to: '/care/settings', icon: Settings },
    ],
  },
  Nurse: {
    subtitle: 'Nursing & Vitals',
    workspace: [
      { label: 'Dashboard', to: '/care/dashboard', icon: LayoutDashboard },
      { label: 'Patients', to: '/care/patients', icon: Users },
      { label: 'Appointments', to: '/care/appointments', icon: CalendarClock },
      { label: 'Encounters & Vitals', to: '/care/encounters', icon: Activity },
      { label: 'SOAP Drafts', to: '/care/soap-notes', icon: FileText },
      { label: 'Prescriptions', to: '/care/prescriptions', icon: Pill },
    ],
    admin: [],
  },
  BillingStaff: {
    subtitle: 'Revenue Cycle & Billing',
    workspace: [
      { label: 'Dashboard', to: '/care/dashboard', icon: LayoutDashboard },
      { label: 'Patients', to: '/care/patients', icon: Users },
      { label: 'Claims & Pre-Auth', to: '/care/claims', icon: CreditCard },
    ],
    admin: [
      { label: 'Reports', to: '/care/reports', icon: BarChart3 },
    ],
  },
  Admin: {
    subtitle: 'Healthcare Administration',
    workspace: [
      { label: 'Dashboard', to: '/care/dashboard', icon: LayoutDashboard },
      { label: 'Patients', to: '/care/patients', icon: Users },
      { label: 'Appointments', to: '/care/appointments', icon: CalendarClock },
      { label: 'Encounters', to: '/care/encounters', icon: Activity },
      { label: 'SOAP Notes', to: '/care/soap-notes', icon: FileText },
      { label: 'Prescriptions', to: '/care/prescriptions', icon: Pill },
      { label: 'Claims & Billing', to: '/care/claims', icon: CreditCard },
    ],
    admin: [
      { label: 'Reports', to: '/care/reports', icon: BarChart3 },
      { label: 'User Management', to: '/hrms/users', icon: ShieldCheck },
      { label: 'Practice Settings', to: '/hrms/settings', icon: Settings },
      { label: 'HRMS Admin', to: '/hrms/dashboard', icon: Building2 },
    ],
  },
  Patient: {
    subtitle: 'Patient Portal',
    workspace: [
      { label: 'Dashboard', to: '/portal/dashboard', icon: LayoutDashboard },
      { label: 'My Profile', to: '/portal/profile', icon: UserCheck },
      { label: 'My Appointments', to: '/portal/appointments', icon: CalendarClock },
      { label: 'Signed Visit Summaries', to: '/portal/visit-summaries', icon: Stethoscope },
      { label: 'My Prescriptions', to: '/portal/prescriptions', icon: Pill },
      { label: 'Billing Statements', to: '/portal/statements', icon: FileCheck2 },
    ],
    admin: [],
  },
};

const ROUTE_BREADCRUMBS = [
  { prefix: '/care/dashboard', label: 'Dashboard' },
  { prefix: '/care/patients', label: 'Patients' },
  { prefix: '/care/appointments', label: 'Appointments' },
  { prefix: '/care/encounters', label: 'Encounters' },
  { prefix: '/care/soap-notes', label: 'SOAP Notes' },
  { prefix: '/care/prescriptions', label: 'Prescriptions' },
  { prefix: '/care/claims', label: 'Claims & Billing' },
  { prefix: '/care/reports', label: 'Reports' },
  { prefix: '/care/settings', label: 'Practice Settings' },
  { prefix: '/portal/dashboard', label: 'Patient Dashboard' },
  { prefix: '/portal/profile', label: 'My Profile' },
  { prefix: '/portal/appointments', label: 'My Appointments' },
  { prefix: '/portal/visit-summaries', label: 'Signed Visit Summaries' },
  { prefix: '/portal/prescriptions', label: 'My Prescriptions' },
  { prefix: '/portal/statements', label: 'Billing Statements' },
];

export default function CareWorkspaceLayout() {
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [sidebarOpen, setSidebarOpen] = useState(false);

  const menu = ROLE_MENUS[user?.role] || ROLE_MENUS.Patient;
  const crumb = ROUTE_BREADCRUMBS.find((r) => location.pathname.startsWith(r.prefix))?.label || 'Workspace';
  const initials = (user?.fullName || 'CB')
    .split(' ')
    .filter(Boolean)
    .map((p) => p[0])
    .join('')
    .slice(0, 2)
    .toUpperCase();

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
          onClick={() => setSidebarOpen(false)}
          className={({ isActive }) =>
            `flex items-center gap-3 px-3 py-2.5 rounded-lg text-sm font-medium transition-colors ${
              isActive
                ? 'bg-[#244365] text-white'
                : 'text-[#c8d5e8] hover:bg-[#1e3958] hover:text-white'
            }`
          }
        >
          <Icon className="w-4 h-4 shrink-0" />
          <span>{item.label}</span>
        </NavLink>
      );
    });

  return (
    <div className="min-h-screen flex bg-[#f4f7fb] text-[#17253b]">
      {sidebarOpen && (
        <div
          className="fixed inset-0 bg-slate-900/40 z-30 lg:hidden"
          onClick={() => setSidebarOpen(false)}
        />
      )}

      <aside
        className={`fixed inset-y-0 left-0 z-40 w-62 bg-[#142b4a] text-[#dce7f6] flex flex-col p-3.5 transition-transform duration-200 lg:static lg:translate-x-0 ${
          sidebarOpen ? 'translate-x-0' : '-translate-x-full'
        }`}
      >
        <div className="flex items-center justify-between px-2 pb-6 pt-1">
          <div className="flex items-center gap-2.5">
            <div className="w-8 h-8 rounded-lg bg-[#20b6a7] text-white flex items-center justify-center">
              <HeartPulse className="w-5 h-5" />
            </div>
            <div>
              <p className="text-base font-bold text-white leading-tight">CareBridge</p>
              <p className="text-[10px] uppercase tracking-widest text-[#8fa5c2]">{menu.subtitle}</p>
            </div>
          </div>
          <button
            type="button"
            onClick={() => setSidebarOpen(false)}
            className="lg:hidden p-1 text-[#c8d5e8] hover:text-white cursor-pointer"
          >
            <X className="w-5 h-5" />
          </button>
        </div>

        <nav className="flex-1 space-y-1 overflow-y-auto">
          <p className="px-3 pt-1 pb-1.5 text-[10px] font-semibold uppercase tracking-widest text-[#8fa5c2]">
            Workspace
          </p>
          {renderLinks(menu.workspace)}

          {menu.admin.length > 0 && (
            <>
              <p className="px-3 pt-4 pb-1.5 text-[10px] font-semibold uppercase tracking-widest text-[#8fa5c2]">
                Administration
              </p>
              {renderLinks(menu.admin)}
            </>
          )}
        </nav>

        <div className="mt-auto border-t border-[#315071] pt-3 px-2 space-y-3">
          <div className="flex items-center gap-2.5">
            <div className="w-8 h-8 rounded-full bg-[#dbeafe] text-[#1d4ed8] font-bold text-xs flex items-center justify-center shrink-0">
              {initials}
            </div>
            <div className="min-w-0">
              <p className="text-xs font-semibold text-white truncate">{user?.fullName}</p>
              <p className="text-[11px] text-[#a9bad0]">{user?.role}</p>
            </div>
          </div>
          <button
            type="button"
            onClick={handleLogout}
            className="w-full flex items-center gap-2 px-2.5 py-2 rounded-lg text-xs font-semibold text-red-200 hover:bg-red-500/20 cursor-pointer"
          >
            <LogOut className="w-4 h-4" />
            Sign Out
          </button>
        </div>
      </aside>

      <div className="flex-1 flex flex-col min-w-0">
        <header className="h-16 bg-white border-b border-[#e5ebf2] px-4 sm:px-7 flex items-center justify-between sticky top-0 z-10">
          <div className="flex items-center gap-3">
            <button
              type="button"
              onClick={() => setSidebarOpen(true)}
              className="lg:hidden p-2 rounded-lg border border-[#e5ebf2] text-[#34445c] cursor-pointer"
            >
              <Menu className="w-4 h-4" />
            </button>
            <div className="text-sm text-[#718096]">
              CareBridge <span className="mx-1.5 text-[#b6c0ce]">/</span>
              <strong className="text-[#17253b]">{crumb}</strong>
            </div>
          </div>

          <div className="flex items-center gap-3">
            <span className="hidden sm:inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-xs font-semibold bg-[#eaf1ff] text-[#2458bd]">
              <ClipboardList className="w-3.5 h-3.5" />
              JWT Role: {user?.role}
            </span>
            <div className="flex items-center gap-2">
              <div className="w-8 h-8 rounded-full bg-[#dbeafe] text-[#1d4ed8] font-bold text-xs flex items-center justify-center">
                {initials}
              </div>
              <span className="hidden md:inline text-sm font-semibold text-[#17253b]">{user?.fullName}</span>
            </div>
          </div>
        </header>

        <main className="flex-1 p-4 sm:p-7 max-w-[1440px] w-full mx-auto">
          <Outlet />
        </main>
      </div>
    </div>
  );
}
