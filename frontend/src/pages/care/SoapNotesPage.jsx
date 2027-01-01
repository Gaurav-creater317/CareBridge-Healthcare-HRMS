import { useCallback, useEffect, useState } from 'react';
import { useSearchParams } from 'react-router-dom';
import { CheckCircle2, FileText, Lock, Plus, Save } from 'lucide-react';
import { useAuth } from '../../context/AuthContext';
import clinicalService from '../../services/clinicalService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';
import { formatDate, formatDateTime } from '../../utils/dateUtils';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import ErrorState from '../../components/common/ErrorState';

export default function SoapNotesPage() {
  const { user } = useAuth();
  const [searchParams, setSearchParams] = useSearchParams();
  const { showSuccess, showError } = useToast();

  const isDoctor = user?.role === 'Doctor';
  const canDraft = ['Doctor', 'Nurse'].includes(user?.role);

  const [encounters, setEncounters] = useState([]);
  const [selectedEncounterId, setSelectedEncounterId] = useState(searchParams.get('encounterId') || '');
  const [encounterDetail, setEncounterDetail] = useState(null);
  const [soapNote, setSoapNote] = useState(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState('');

  const [draft, setDraft] = useState({
    subjective: '',
    objective: '',
    assessment: '',
    plan: '',
    allergiesReviewed: 'Not documented',
    medicationReconciliation: 'Not documented',
    followUpTimeframe: '',
    visitDisposition: 'Home',
  });

  const [amendReason, setAmendReason] = useState('');
  const [amendText, setAmendText] = useState('');

  const loadEncounterWorklist = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const res = await clinicalService.getEncounters({ page: 1, pageSize: 30 });
      const items = res.items || [];
      setEncounters(items);

      const urlId = searchParams.get('encounterId');
      const targetId = urlId || (items[0]?.id ? String(items[0].id) : '');
      setSelectedEncounterId(targetId);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load encounters for SOAP documentation.'));
    } finally {
      setLoading(false);
    }
  }, [searchParams]);

  useEffect(() => {
    loadEncounterWorklist();
  }, [loadEncounterWorklist]);

  const loadSelectedSoap = useCallback(async (encounterId) => {
    if (!encounterId) {
      setEncounterDetail(null);
      setSoapNote(null);
      return;
    }

    try {
      const enc = await clinicalService.getEncounterById(Number(encounterId));
      setEncounterDetail(enc);

      try {
        const note = await clinicalService.getSoapByEncounter(Number(encounterId));
        setSoapNote(note);
        setDraft({
          subjective: note.subjective || '',
          objective: note.objective || '',
          assessment: note.assessment || '',
          plan: note.plan || '',
          allergiesReviewed: note.allergiesReviewed || 'Not documented',
          medicationReconciliation: note.medicationReconciliation || 'Not documented',
          followUpTimeframe: note.followUpTimeframe || '',
          visitDisposition: note.visitDisposition || 'Home',
        });
      } catch (err) {
        if (err?.response?.status === 404) {
          setSoapNote(null);
          setDraft({
            subjective: '',
            objective: '',
            assessment: '',
            plan: '',
            allergiesReviewed: 'Not documented',
            medicationReconciliation: 'Not documented',
            followUpTimeframe: '',
            visitDisposition: 'Home',
          });
        }
      }
    } catch (err) {
      showError(getApiErrorMessage(err, 'Unable to load encounter note.'));
    }
  }, [showError]);

  useEffect(() => {
    if (selectedEncounterId) {
      loadSelectedSoap(selectedEncounterId);
    }
  }, [selectedEncounterId, loadSelectedSoap]);

  const handleSaveDraft = async () => {
    if (!selectedEncounterId) return;
    setSaving(true);
    try {
      const saved = await clinicalService.saveSoapDraft({
        encounterId: Number(selectedEncounterId),
        ...draft,
      });
      setSoapNote(saved);
      showSuccess('SOAP note draft saved to SQL Server.');
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to save SOAP draft.'));
    } finally {
      setSaving(false);
    }
  };

  const handleSign = async () => {
    if (!selectedEncounterId) return;
    setSaving(true);
    try {
      let targetNoteId = soapNote?.id;
      if (!targetNoteId || !soapNote?.isLocked) {
        const saved = await clinicalService.saveSoapDraft({
          encounterId: Number(selectedEncounterId),
          ...draft,
        });
        targetNoteId = saved.id;
      }

      const signed = await clinicalService.signSoapNote(targetNoteId);
      setSoapNote(signed);
      showSuccess('SOAP note signed and locked.');
      loadEncounterWorklist();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to sign SOAP note.'));
    } finally {
      setSaving(false);
    }
  };

  const handleAddAmendment = async (e) => {
    e.preventDefault();
    if (!soapNote?.id) return;
    setSaving(true);
    try {
      const updated = await clinicalService.addSoapAmendment(soapNote.id, {
        reason: amendReason,
        amendmentText: amendText,
      });
      setSoapNote(updated);
      setAmendReason('');
      setAmendText('');
      showSuccess('Amendment recorded in audit history.');
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to add amendment.'));
    } finally {
      setSaving(false);
    }
  };

  if (loading) {
    return <LoadingSpinner label="Loading clinical SOAP workspace..." />;
  }

  if (error) {
    return <ErrorState title="SOAP Workspace Error" message={error} onRetry={loadEncounterWorklist} />;
  }

  const isLocked = Boolean(soapNote?.isLocked);

  return (
    <div className="space-y-5">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-[#17253b]">SOAP Note</h1>
          <p className="text-sm text-[#718096]">
            Structured clinical documentation with Doctor-only signing, note locking, and amendments.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2">
          <select
            value={selectedEncounterId}
            onChange={(e) => {
              setSelectedEncounterId(e.target.value);
              setSearchParams(e.target.value ? { encounterId: e.target.value } : {});
            }}
            className="px-3 py-2 text-xs font-semibold border border-[#e5ebf2] rounded-lg bg-white"
          >
            {encounters.map((enc) => (
              <option key={enc.id} value={enc.id}>
                {enc.encounterCode} — {enc.patientName} ({enc.soapStatus === 'Signed' ? 'Signed' : 'Draft/Open'})
              </option>
            ))}
          </select>

          {canDraft && !isLocked && (
            <button
              type="button"
              disabled={saving || !selectedEncounterId}
              onClick={handleSaveDraft}
              className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-[#eef4ff] text-[#2458bd] text-xs font-semibold hover:brightness-95 cursor-pointer disabled:opacity-60"
            >
              <Save className="w-4 h-4" />
              Save Draft
            </button>
          )}

          {isDoctor && !isLocked && (
            <button
              type="button"
              disabled={saving || !selectedEncounterId}
              onClick={handleSign}
              className="inline-flex items-center gap-1.5 px-4 py-2 rounded-lg bg-[#2563eb] text-white text-xs font-semibold hover:brightness-95 cursor-pointer disabled:opacity-60"
            >
              <CheckCircle2 className="w-4 h-4" />
              Sign & Lock Note
            </button>
          )}
        </div>
      </div>

      {encounterDetail && (
        <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs space-y-4">
          <div className="flex flex-wrap items-center justify-between gap-2">
            <div>
              <h2 className="text-sm font-bold text-[#17253b]">Encounter Details</h2>
              <p className="text-xs text-[#718096]">
                {encounterDetail.encounterCode} · {encounterDetail.patientName} ({encounterDetail.patientCode}) · {encounterDetail.visitType} · {formatDate(encounterDetail.encounterDate)} · Provider: {encounterDetail.providerName}
              </p>
            </div>
            <span
              className={`inline-flex items-center gap-1 px-3 py-1 rounded-full text-xs font-bold ${
                isLocked ? 'bg-[#e8f7f0] text-[#137a52]' : 'bg-[#fff5df] text-[#9a650d]'
              }`}
            >
              {isLocked ? <Lock className="w-3.5 h-3.5" /> : <FileText className="w-3.5 h-3.5" />}
              {isLocked ? `Signed & Locked by ${soapNote.signedByName}` : soapNote ? 'Draft' : 'New Draft'}
            </span>
          </div>

          {encounterDetail.latestVitals && (
            <div className="grid grid-cols-2 sm:grid-cols-5 gap-3 p-3 rounded-lg bg-[#f4f7fb] border border-[#e5ebf2] text-xs">
              <div><span className="text-[#718096] block">Blood Pressure</span><strong>{encounterDetail.latestVitals.bloodPressure} mmHg</strong></div>
              <div><span className="text-[#718096] block">Heart Rate</span><strong>{encounterDetail.latestVitals.heartRate} bpm</strong></div>
              <div><span className="text-[#718096] block">Temp</span><strong>{encounterDetail.latestVitals.temperatureF} °F</strong></div>
              <div><span className="text-[#718096] block">Resp Rate</span><strong>{encounterDetail.latestVitals.respiratoryRate} /min</strong></div>
              <div><span className="text-[#718096] block">SpO2</span><strong>{encounterDetail.latestVitals.spo2Percent}%</strong></div>
            </div>
          )}
        </div>
      )}

      <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs space-y-4">
        <h2 className="text-sm font-bold text-[#17253b]">Clinical Note (S / O / A / P)</h2>
        {[
          { key: 'subjective', label: 'S — Subjective', rows: 4, hint: 'Chief complaint, history of present illness, ROS...' },
          { key: 'objective', label: 'O — Objective', rows: 4, hint: 'Vitals, exam findings, diagnostic results reviewed...' },
          { key: 'assessment', label: 'A — Assessment', rows: 3, hint: 'Primary assessment, diagnoses, clinical reasoning...' },
          { key: 'plan', label: 'P — Plan', rows: 4, hint: 'Treatment, medication plan, labs, referrals, follow-up...' },
        ].map((sec) => (
          <div key={sec.key}>
            <label className="block text-xs font-bold text-[#17253b] mb-1.5">{sec.label}</label>
            <textarea
              rows={sec.rows}
              disabled={!canDraft || isLocked}
              value={draft[sec.key]}
              placeholder={sec.hint}
              onChange={(e) => setDraft({ ...draft, [sec.key]: e.target.value })}
              className="w-full px-3 py-2 text-sm border border-[#e5ebf2] rounded-lg disabled:bg-slate-50 disabled:text-slate-600"
            />
          </div>
        ))}

        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3 pt-2 text-xs">
          <div>
            <label className="block font-semibold mb-1">Allergies Reviewed</label>
            <select disabled={!canDraft || isLocked} value={draft.allergiesReviewed} onChange={(e) => setDraft({ ...draft, allergiesReviewed: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white disabled:bg-slate-50">
              <option>Not documented</option>
              <option>Yes</option>
              <option>No known allergies</option>
            </select>
          </div>
          <div>
            <label className="block font-semibold mb-1">Medication Reconciliation</label>
            <select disabled={!canDraft || isLocked} value={draft.medicationReconciliation} onChange={(e) => setDraft({ ...draft, medicationReconciliation: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white disabled:bg-slate-50">
              <option>Not documented</option>
              <option>Completed</option>
              <option>Not completed</option>
            </select>
          </div>
          <div>
            <label className="block font-semibold mb-1">Follow-Up Timeframe</label>
            <input disabled={!canDraft || isLocked} value={draft.followUpTimeframe} placeholder="e.g. 2 weeks" onChange={(e) => setDraft({ ...draft, followUpTimeframe: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg disabled:bg-slate-50" />
          </div>
          <div>
            <label className="block font-semibold mb-1">Visit Disposition</label>
            <select disabled={!canDraft || isLocked} value={draft.visitDisposition} onChange={(e) => setDraft({ ...draft, visitDisposition: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white disabled:bg-slate-50">
              <option>Home</option>
              <option>Referral</option>
              <option>Emergency evaluation</option>
              <option>Admit</option>
            </select>
          </div>
        </div>
      </div>

      {isLocked && (
        <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs space-y-4">
          <div className="flex items-center justify-between">
            <div>
              <h2 className="text-sm font-bold text-[#17253b]">Audit History & Amendments</h2>
              <p className="text-xs text-[#718096]">
                Signed on {formatDateTime(soapNote.signedAtUtc)} by {soapNote.signedByName}. Locked notes accept append-only Doctor amendments.
              </p>
            </div>
          </div>

          {soapNote.amendments?.length > 0 && (
            <div className="space-y-2">
              {soapNote.amendments.map((am) => (
                <div key={am.id} className="p-3 rounded-lg bg-slate-50 border border-[#e5ebf2] text-xs">
                  <div className="flex justify-between font-semibold text-[#17253b]">
                    <span>{am.reason}</span>
                    <span className="text-[#718096]">{am.amendedByName} · {formatDateTime(am.amendedAtUtc)}</span>
                  </div>
                  <p className="text-[#34445c] mt-1">{am.amendmentText}</p>
                </div>
              ))}
            </div>
          )}

          {isDoctor && (
            <form onSubmit={handleAddAmendment} className="grid grid-cols-1 md:grid-cols-3 gap-3 pt-2 text-xs">
              <input
                required
                placeholder="Amendment reason *"
                value={amendReason}
                onChange={(e) => setAmendReason(e.target.value)}
                className="px-3 py-2 border border-[#e5ebf2] rounded-lg"
              />
              <input
                required
                placeholder="Addendum / correction details *"
                value={amendText}
                onChange={(e) => setAmendText(e.target.value)}
                className="px-3 py-2 border border-[#e5ebf2] rounded-lg"
              />
              <button
                type="submit"
                disabled={saving}
                className="inline-flex items-center justify-center gap-1.5 px-4 py-2 rounded-lg bg-[#142b4a] text-white font-semibold cursor-pointer"
              >
                <Plus className="w-4 h-4" />
                Add Amendment
              </button>
            </form>
          )}
        </div>
      )}
    </div>
  );
}
