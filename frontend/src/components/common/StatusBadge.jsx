export default function StatusBadge({ status }) {
  const normalized = (status || '').toLowerCase();

  const styleMap = {
    pending: 'bg-amber-50 text-amber-700 border-amber-200',
    approved: 'bg-emerald-50 text-emerald-700 border-emerald-200',
    rejected: 'bg-red-50 text-red-700 border-red-200',
    active: 'bg-emerald-50 text-emerald-700 border-emerald-200',
    inactive: 'bg-red-50 text-red-700 border-red-200',
    onleave: 'bg-sky-50 text-sky-700 border-sky-200',
    resigned: 'bg-slate-100 text-slate-600 border-slate-300',
    present: 'bg-emerald-50 text-emerald-700 border-emerald-200',
    absent: 'bg-red-50 text-red-700 border-red-200',
    halfday: 'bg-amber-50 text-amber-700 border-amber-200',
    paidleave: 'bg-blue-50 text-blue-700 border-blue-200',
    notmarked: 'bg-slate-100 text-slate-600 border-slate-200',
    holiday: 'bg-violet-50 text-violet-700 border-violet-200',
    weeklyoff: 'bg-slate-100 text-slate-500 border-slate-200',
    earning: 'bg-emerald-50 text-emerald-700 border-emerald-200',
    deduction: 'bg-red-50 text-red-700 border-red-200',
    draft: 'bg-amber-50 text-amber-700 border-amber-200',
    locked: 'bg-sky-50 text-sky-700 border-sky-200',
    disbursed: 'bg-teal-50 text-teal-700 border-teal-200',
  };

  return (
    <span
      className={`inline-flex items-center gap-1.5 px-2.5 py-0.5 rounded-full text-xs font-semibold border ${
        styleMap[normalized] || 'bg-slate-100 text-slate-700 border-slate-200'
      }`}
    >
      <span className="w-1.5 h-1.5 rounded-full bg-current" />
      {status}
    </span>
  );
}
