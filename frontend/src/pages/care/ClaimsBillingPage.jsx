import { useCallback, useEffect, useState } from 'react';
import { Check, CreditCard, DollarSign, Download, Plus, Search, X } from 'lucide-react';
import billingService from '../../services/billingService';
import preAuthorizationService from '../../services/preAuthorizationService';
import patientService from '../../services/patientService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';
import { formatDate, getTodayIsoDate } from '../../utils/dateUtils';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import ErrorState from '../../components/common/ErrorState';
import Pagination from '../../components/common/Pagination';

export default function ClaimsBillingPage() {
  const { showSuccess, showError } = useToast();
  const [tab, setTab] = useState('claims');

  const [summary, setSummary] = useState(null);
  const [claimsData, setClaimsData] = useState({ items: [], totalCount: 0, page: 1, pageSize: 15, totalPages: 1 });
  const [preAuthData, setPreAuthData] = useState({ items: [], totalCount: 0, page: 1, pageSize: 15, totalPages: 1 });
  const [page, setPage] = useState(1);
  const [search, setSearch] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const [createOpen, setCreateOpen] = useState(false);
  const [patients, setPatients] = useState([]);
  const [claimForm, setClaimForm] = useState({ patientId: '', payerName: 'Aetna', serviceDate: getTodayIsoDate(), billedAmount: '' });

  const [payClaim, setPayClaim] = useState(null);
  const [payForm, setPayForm] = useState({ amount: '', paymentDate: getTodayIsoDate(), method: 'InsurancePayer', referenceNumber: '' });

  const [denyClaimTarget, setDenyClaimTarget] = useState(null);
  const [denialReason, setDenialReason] = useState('');

  const loadBilling = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [sum, claims, preAuths] = await Promise.all([
        billingService.getSummary(),
        billingService.getClaims({ page, pageSize: 15, status: statusFilter, search }),
        preAuthorizationService.getPreAuthorizations({ page, pageSize: 15, search }),
      ]);
      setSummary(sum);
      setClaimsData(claims);
      setPreAuthData(preAuths);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load billing workspace.'));
    } finally {
      setLoading(false);
    }
  }, [page, statusFilter, search]);

  useEffect(() => {
    loadBilling();
  }, [loadBilling]);

  const openNewClaim = async () => {
    setCreateOpen(true);
    try {
      const patRes = await patientService.getPatients({ page: 1, pageSize: 50 });
      setPatients(patRes.items || []);
      if (patRes.items?.[0]?.id) {
        setClaimForm((prev) => ({ ...prev, patientId: String(patRes.items[0].id) }));
      }
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to load patients.'));
    }
  };

  const handleCreateClaim = async (e) => {
    e.preventDefault();
    try {
      await billingService.createClaim({
        patientId: Number(claimForm.patientId),
        payerName: claimForm.payerName,
        serviceDate: claimForm.serviceDate,
        billedAmount: Number(claimForm.billedAmount),
      });
      showSuccess('Insurance claim created.');
      setCreateOpen(false);
      loadBilling();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to create claim.'));
    }
  };

  const handlePostPayment = async (e) => {
    e.preventDefault();
    if (!payClaim) return;
    try {
      await billingService.recordPayment(payClaim.id, {
        amount: Number(payForm.amount),
        paymentDate: payForm.paymentDate,
        method: payForm.method,
        referenceNumber: payForm.referenceNumber,
      });
      showSuccess('Payment posted to claim.');
      setPayClaim(null);
      loadBilling();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to post payment.'));
    }
  };

  const handleDenyClaim = async (e) => {
    e.preventDefault();
    if (!denyClaimTarget) return;
    try {
      await billingService.denyClaim(denyClaimTarget.id, denialReason);
      showSuccess('Claim marked denied.');
      setDenyClaimTarget(null);
      setDenialReason('');
      loadBilling();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to deny claim.'));
    }
  };

  const handlePreAuthAction = async (id, approve) => {
    try {
      if (approve) {
        await preAuthorizationService.approvePreAuthorization(id, 'Approved by billing team');
        showSuccess('Pre-authorization approved.');
      } else {
        await preAuthorizationService.denyPreAuthorization(id, 'Denied during payer eligibility review');
        showSuccess('Pre-authorization denied.');
      }
      loadBilling();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to update pre-authorization.'));
    }
  };

  if (loading && !summary) {
    return <LoadingSpinner label="Loading claims and billing summary..." />;
  }

  if (error) {
    return <ErrorState title="Billing Error" message={error} onRetry={loadBilling} />;
  }

  return (
    <div className="space-y-5">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div>
          <h1 className="text-2xl font-bold text-[#17253b]">Claims &amp; Billing</h1>
          <p className="text-sm text-[#718096]">Track insurance claims, payments, denials, and pre-authorization decisions.</p>
        </div>
        <button
          type="button"
          onClick={openNewClaim}
          className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-[#2563eb] text-white text-sm font-semibold hover:brightness-95 cursor-pointer self-start sm:self-auto"
        >
          <Plus className="w-4 h-4" />
          Create Claim
        </button>
      </div>

      {summary && (
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
          <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
            <p className="text-xs text-[#718096]">Submitted Claims</p>
            <p className="text-2xl font-bold mt-1">{summary.submittedCount}</p>
            <p className="text-xs text-[#2563eb] mt-1">${summary.submittedAmount.toFixed(2)} billed</p>
          </div>
          <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
            <p className="text-xs text-[#718096]">Paid Claims</p>
            <p className="text-2xl font-bold mt-1">{summary.paidCount}</p>
            <p className="text-xs text-[#16845b] mt-1">${summary.paidAmount.toFixed(2)} received</p>
          </div>
          <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
            <p className="text-xs text-[#718096]">Denied Claims</p>
            <p className="text-2xl font-bold mt-1">{summary.deniedCount}</p>
            <p className="text-xs text-[#c24141] mt-1">${summary.deniedAmount.toFixed(2)} to review</p>
          </div>
          <div className="bg-white border border-[#e5ebf2] rounded-xl p-5 shadow-xs">
            <p className="text-xs text-[#718096]">Pending Pre-Auths</p>
            <p className="text-2xl font-bold mt-1">{summary.pendingPreAuthorizations}</p>
            <p className="text-xs text-[#b7791f] mt-1">{summary.totalPreAuthorizations} total requests</p>
          </div>
        </div>
      )}

      <div className="flex gap-2 border-b border-[#e5ebf2]">
        <button
          type="button"
          onClick={() => { setTab('claims'); setPage(1); }}
          className={`px-4 py-2 text-sm font-semibold border-b-2 cursor-pointer ${tab === 'claims' ? 'border-[#2563eb] text-[#2563eb]' : 'border-transparent text-[#718096]'}`}
        >
          Insurance Claims
        </button>
        <button
          type="button"
          onClick={() => { setTab('preauths'); setPage(1); }}
          className={`px-4 py-2 text-sm font-semibold border-b-2 cursor-pointer ${tab === 'preauths' ? 'border-[#2563eb] text-[#2563eb]' : 'border-transparent text-[#718096]'}`}
        >
          Pre-Authorizations ({preAuthData.totalCount})
        </button>
      </div>

      <div className="bg-white border border-[#e5ebf2] rounded-xl shadow-xs overflow-hidden">
        <div className="p-4 border-b border-[#e5ebf2] flex flex-col sm:flex-row gap-3">
          <div className="relative flex-1">
            <Search className="w-4 h-4 text-[#8491a3] absolute left-3 top-1/2 -translate-y-1/2" />
            <input
              type="text"
              value={search}
              onChange={(e) => { setSearch(e.target.value); setPage(1); }}
              placeholder="Search claim #, patient, or payer..."
              className="w-full pl-9 pr-3 py-2 text-sm border border-[#e5ebf2] rounded-lg"
            />
          </div>
          {tab === 'claims' && (
            <select value={statusFilter} onChange={(e) => { setStatusFilter(e.target.value); setPage(1); }} className="px-3 py-2 text-sm border border-[#e5ebf2] rounded-lg bg-white">
              <option value="">All Statuses</option>
              <option value="Submitted">Submitted</option>
              <option value="InProcess">In Process</option>
              <option value="Paid">Paid</option>
              <option value="Denied">Denied</option>
            </select>
          )}
        </div>

        {tab === 'claims' ? (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left border-collapse text-xs">
                <thead>
                  <tr className="bg-[#f9fbfd] text-[10px] uppercase tracking-wider text-[#8491a3] border-b border-[#e5ebf2]">
                    <th className="py-3 px-4">Claim ID</th>
                    <th className="py-3 px-4">Patient</th>
                    <th className="py-3 px-4">Payer</th>
                    <th className="py-3 px-4">Service Date</th>
                    <th className="py-3 px-4">Billed / Paid</th>
                    <th className="py-3 px-4">Status</th>
                    <th className="py-3 px-4 text-right">Actions</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-[#f0f3f7]">
                  {claimsData.items.map((c) => (
                    <tr key={c.id} className="hover:bg-slate-50/70">
                      <td className="py-3 px-4 font-mono font-semibold">{c.claimNumber}</td>
                      <td className="py-3 px-4">
                        <p className="font-semibold text-[#17253b]">{c.patientName}</p>
                        <p className="text-[11px] text-[#718096]">{c.patientCode}</p>
                      </td>
                      <td className="py-3 px-4">{c.payerName}</td>
                      <td className="py-3 px-4">{formatDate(c.serviceDate)}</td>
                      <td className="py-3 px-4">
                        <p className="font-semibold">${c.billedAmount.toFixed(2)}</p>
                        <p className="text-[11px] text-[#16845b]">Paid: ${c.paidAmount.toFixed(2)}</p>
                      </td>
                      <td className="py-3 px-4">
                        <span
                          className={`px-2.5 py-0.5 rounded-full font-semibold ${
                            c.status === 'Paid'
                              ? 'bg-[#e8f7f0] text-[#137a52]'
                              : c.status === 'Denied'
                              ? 'bg-[#fdecec] text-[#b33737]'
                              : c.status === 'InProcess'
                              ? 'bg-[#fff5df] text-[#9a650d]'
                              : 'bg-[#eaf1ff] text-[#2458bd]'
                          }`}
                        >
                          {c.status}
                        </span>
                      </td>
                      <td className="py-3 px-4 text-right">
                        {c.status !== 'Paid' && c.status !== 'Denied' && (
                          <div className="flex justify-end gap-1.5">
                            <button
                              type="button"
                              onClick={() => {
                                setPayClaim(c);
                                setPayForm({
                                  amount: String(c.balanceAmount.toFixed(2)),
                                  paymentDate: getTodayIsoDate(),
                                  method: 'InsurancePayer',
                                  referenceNumber: `EFT-${c.id}01`,
                                });
                              }}
                              className="inline-flex items-center gap-1 px-2.5 py-1 rounded border border-emerald-200 text-emerald-700 hover:bg-emerald-50 font-semibold cursor-pointer"
                            >
                              <DollarSign className="w-3 h-3" />
                              Post Payment
                            </button>
                            <button
                              type="button"
                              onClick={() => setDenyClaimTarget(c)}
                              className="px-2 py-1 rounded border border-red-200 text-red-700 hover:bg-red-50 font-semibold cursor-pointer"
                            >
                              Deny
                            </button>
                          </div>
                        )}
                      </td>
                    </tr>
                  ))}
                  {claimsData.items.length === 0 && (
                    <tr><td colSpan={7} className="py-6 text-center text-[#718096]">No claims found.</td></tr>
                  )}
                </tbody>
              </table>
            </div>
            <div className="p-4 border-t border-[#e5ebf2]">
              <Pagination page={claimsData.page} totalPages={claimsData.totalPages || 1} totalCount={claimsData.totalCount} pageSize={claimsData.pageSize} onPageChange={setPage} />
            </div>
          </>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="bg-[#f9fbfd] text-[10px] uppercase tracking-wider text-[#8491a3] border-b border-[#e5ebf2]">
                  <th className="py-3 px-4">PA #</th>
                  <th className="py-3 px-4">Patient</th>
                  <th className="py-3 px-4">Procedure &amp; Payer</th>
                  <th className="py-3 px-4">Est. Cost</th>
                  <th className="py-3 px-4">Status</th>
                  <th className="py-3 px-4 text-right">Review Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#f0f3f7]">
                {preAuthData.items.map((pa) => (
                  <tr key={pa.id}>
                    <td className="py-3 px-4 font-mono font-semibold">{pa.requestNumber}</td>
                    <td className="py-3 px-4">{pa.patientName} ({pa.patientCode})</td>
                    <td className="py-3 px-4">
                      <p className="font-semibold">{pa.requestedProcedure}</p>
                      <p className="text-[11px] text-[#718096]">{pa.insuranceProvider} · {pa.insurancePolicyNumber}</p>
                    </td>
                    <td className="py-3 px-4 font-semibold">${Number(pa.estimatedCost).toFixed(2)}</td>
                    <td className="py-3 px-4">
                      <span
                        className={`px-2.5 py-0.5 rounded-full font-semibold ${
                          pa.status === 'Approved'
                            ? 'bg-[#e8f7f0] text-[#137a52]'
                            : pa.status === 'Denied'
                            ? 'bg-[#fdecec] text-[#b33737]'
                            : 'bg-[#fff5df] text-[#9a650d]'
                        }`}
                      >
                        {pa.status}
                      </span>
                    </td>
                    <td className="py-3 px-4 text-right">
                      <div className="flex justify-end gap-1.5">
                        {pa.documents?.[0] && (
                          <button
                            type="button"
                            onClick={() => preAuthorizationService.downloadDocument(pa.id, pa.documents[0].id, pa.documents[0].originalFileName)}
                            className="inline-flex items-center gap-1 px-2 py-1 rounded border border-[#e5ebf2] font-semibold cursor-pointer"
                          >
                            <Download className="w-3 h-3" />Doc
                          </button>
                        )}
                        {pa.status === 'Pending' && (
                          <>
                            <button type="button" onClick={() => handlePreAuthAction(pa.id, true)} className="inline-flex items-center gap-1 px-2.5 py-1 rounded border border-emerald-200 text-emerald-700 hover:bg-emerald-50 font-semibold cursor-pointer">
                              <Check className="w-3 h-3" />Approve
                            </button>
                            <button type="button" onClick={() => handlePreAuthAction(pa.id, false)} className="px-2 py-1 rounded border border-red-200 text-red-700 hover:bg-red-50 font-semibold cursor-pointer">
                              Deny
                            </button>
                          </>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
                {preAuthData.items.length === 0 && (
                  <tr><td colSpan={6} className="py-6 text-center text-[#718096]">No pre-authorization requests found.</td></tr>
                )}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {createOpen && (
        <div className="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl w-full max-w-md shadow-xl border border-[#e5ebf2] overflow-hidden">
            <div className="px-5 py-4 border-b border-[#e5ebf2] flex items-center justify-between">
              <h3 className="text-base font-bold text-[#17253b]">Submit Insurance Claim</h3>
              <button type="button" onClick={() => setCreateOpen(false)} className="p-1 text-slate-400 cursor-pointer"><X className="w-5 h-5" /></button>
            </div>
            <form onSubmit={handleCreateClaim} className="p-5 space-y-3 text-xs">
              <div>
                <label className="block font-semibold mb-1">Patient *</label>
                <select required value={claimForm.patientId} onChange={(e) => setClaimForm({ ...claimForm, patientId: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white">
                  {patients.map((p) => (
                    <option key={p.id} value={p.id}>{p.patientCode} — {p.fullName}</option>
                  ))}
                </select>
              </div>
              <div>
                <label className="block font-semibold mb-1">Insurance Payer *</label>
                <input required value={claimForm.payerName} onChange={(e) => setClaimForm({ ...claimForm, payerName: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block font-semibold mb-1">Service Date *</label>
                  <input required type="date" value={claimForm.serviceDate} onChange={(e) => setClaimForm({ ...claimForm, serviceDate: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
                </div>
                <div>
                  <label className="block font-semibold mb-1">Billed Amount ($) *</label>
                  <input required type="number" step="0.01" min="0.01" value={claimForm.billedAmount} onChange={(e) => setClaimForm({ ...claimForm, billedAmount: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
                </div>
              </div>
              <div className="flex justify-end gap-2 pt-2">
                <button type="button" onClick={() => setCreateOpen(false)} className="px-4 py-2 rounded-lg border border-[#e5ebf2] font-semibold cursor-pointer">Cancel</button>
                <button type="submit" className="px-4 py-2 rounded-lg bg-[#2563eb] text-white font-semibold cursor-pointer">Submit Claim</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {payClaim && (
        <div className="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl w-full max-w-sm shadow-xl border border-[#e5ebf2] p-5 space-y-3 text-xs">
            <div className="flex items-center justify-between">
              <h3 className="text-base font-bold text-[#17253b]">Post Payment ({payClaim.claimNumber})</h3>
              <CreditCard className="w-4 h-4 text-[#2563eb]" />
            </div>
            <form onSubmit={handlePostPayment} className="space-y-3">
              <div>
                <label className="block font-semibold mb-1">Amount ($) *</label>
                <input required type="number" step="0.01" min="0.01" value={payForm.amount} onChange={(e) => setPayForm({ ...payForm, amount: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div>
                <label className="block font-semibold mb-1">Method *</label>
                <select value={payForm.method} onChange={(e) => setPayForm({ ...payForm, method: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg bg-white">
                  <option value="InsurancePayer">Insurance Payer</option>
                  <option value="PatientCard">Patient Card</option>
                  <option value="ACH">ACH</option>
                  <option value="Check">Check</option>
                </select>
              </div>
              <div>
                <label className="block font-semibold mb-1">Reference Number *</label>
                <input required value={payForm.referenceNumber} onChange={(e) => setPayForm({ ...payForm, referenceNumber: e.target.value })} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              </div>
              <div className="flex justify-end gap-2">
                <button type="button" onClick={() => setPayClaim(null)} className="px-3 py-1.5 rounded-lg border border-[#e5ebf2] font-semibold cursor-pointer">Cancel</button>
                <button type="submit" className="px-4 py-1.5 rounded-lg bg-[#16845b] text-white font-semibold cursor-pointer">Record Payment</button>
              </div>
            </form>
          </div>
        </div>
      )}

      {denyClaimTarget && (
        <div className="fixed inset-0 bg-slate-900/50 z-50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl w-full max-w-sm shadow-xl border border-[#e5ebf2] p-5 space-y-3 text-xs">
            <h3 className="text-base font-bold text-[#17253b]">Deny Claim ({denyClaimTarget.claimNumber})</h3>
            <form onSubmit={handleDenyClaim} className="space-y-3">
              <textarea required rows={3} placeholder="Enter payer denial reason..." value={denialReason} onChange={(e) => setDenialReason(e.target.value)} className="w-full px-3 py-2 border border-[#e5ebf2] rounded-lg" />
              <div className="flex justify-end gap-2">
                <button type="button" onClick={() => setDenyClaimTarget(null)} className="px-3 py-1.5 rounded-lg border border-[#e5ebf2] font-semibold cursor-pointer">Cancel</button>
                <button type="submit" className="px-4 py-1.5 rounded-lg bg-[#c24141] text-white font-semibold cursor-pointer">Confirm Denial</button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
