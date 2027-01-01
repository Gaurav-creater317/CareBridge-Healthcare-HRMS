import { useEffect, useState } from 'react';
import { Building2, ShieldCheck } from 'lucide-react';
import identityService from '../../services/identityService';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import ErrorState from '../../components/common/ErrorState';

export default function PracticeProfileView() {
  const [settings, setSettings] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  useEffect(() => {
    identityService
      .getPracticeSettings()
      .then(setSettings)
      .catch((err) => setError(err?.response?.data?.message || 'Unable to load practice settings.'))
      .finally(() => setLoading(false));
  }, []);

  if (loading) return <LoadingSpinner label="Loading practice profile..." />;
  if (error || !settings) return <ErrorState title="Practice Settings Unavailable" message={error} />;

  return (
    <div className="space-y-5">
      <div>
        <h1 className="text-2xl font-bold text-[#17253b]">Practice Settings</h1>
        <p className="text-sm text-[#718096]">Organization profile and clinical configuration (read-only for Physicians).</p>
      </div>

      <div className="bg-white border border-[#e5ebf2] rounded-xl p-6 shadow-xs space-y-4">
        <div className="flex items-center gap-3 pb-3 border-b border-[#e5ebf2]">
          <Building2 className="w-6 h-6 text-[#2563eb]" />
          <div>
            <h2 className="text-base font-bold text-[#17253b]">{settings.practiceName}</h2>
            <p className="text-xs text-[#718096]">{settings.specialty} · {settings.city}, {settings.state} · {settings.country}</p>
          </div>
        </div>

        <div className="divide-y divide-[#f0f3f7] text-xs">
          <div className="py-3 flex justify-between items-center">
            <div><strong className="text-[#17253b]">Organization Status</strong><p className="text-[#718096]">{settings.practiceName} ({settings.timeZone})</p></div>
            <span className="px-2.5 py-0.5 rounded-full bg-[#e8f7f0] text-[#137a52] font-semibold">{settings.isActive ? 'Active' : 'Inactive'}</span>
          </div>
          <div className="py-3 flex justify-between items-center">
            <div><strong className="text-[#17253b]">Clinical Interoperability</strong><p className="text-[#718096]">FHIR R4 / HL7 Integration</p></div>
            <span className="px-2.5 py-0.5 rounded-full bg-[#fff5df] text-[#9a650d] font-semibold">{settings.clinicalInteropStatus}</span>
          </div>
          <div className="py-3 flex justify-between items-center">
            <div><strong className="text-[#17253b]">Electronic Claims Clearinghouse</strong><p className="text-[#718096]">EDI Claim Gateway</p></div>
            <span className="px-2.5 py-0.5 rounded-full bg-[#fff5df] text-[#9a650d] font-semibold">{settings.clearinghouseStatus}</span>
          </div>
          <div className="py-3 flex justify-between items-center">
            <div><strong className="text-[#17253b]">Security &amp; Access</strong><p className="text-[#718096]">JWT 6-Role RBAC managed by IdentityService</p></div>
            <span className="inline-flex items-center gap-1 px-2.5 py-0.5 rounded-full bg-[#eaf1ff] text-[#2458bd] font-semibold">
              <ShieldCheck className="w-3.5 h-3.5" />Enforced
            </span>
          </div>
        </div>
      </div>
    </div>
  );
}
