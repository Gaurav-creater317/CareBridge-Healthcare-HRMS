import { useCallback, useEffect, useState } from 'react';
import { useForm } from 'react-hook-form';
import { useSearchParams } from 'react-router-dom';
import {
  FileCheck2,
  Loader2,
  Send,
  Paperclip,
  Eye,
  Download,
  X,
  Search,
} from 'lucide-react';
import patientService from '../../services/patientService';
import preAuthorizationService from '../../services/preAuthorizationService';
import { getApiErrorMessage } from '../../services/api';
import { formatDate, formatDateTime, getTodayIsoDate } from '../../utils/dateUtils';
import useToast from '../../hooks/useToast';
import StatusBadge from '../../components/common/StatusBadge';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';
import Pagination from '../../components/common/Pagination';

export default function PreAuthorization() {
  const [searchParams] = useSearchParams();
  const initialPatientId = searchParams.get('patientId') || '';
  const { showSuccess, showError } = useToast();

  const [patients, setPatients] = useState([]);
  const [loadingPatients, setLoadingPatients] = useState(true);
  const [files, setFiles] = useState([]);

  const [requests, setRequests] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);
  const [page, setPage] = useState(1);
  const [searchText, setSearchText] = useState('');
  const [loadingList, setLoadingList] = useState(true);
  const [listError, setListError] = useState('');

  const [selectedRequest, setSelectedRequest] = useState(null);

  const {
    register,
    handleSubmit,
    watch,
    reset,
    setValue,
    formState: { errors, isSubmitting },
  } = useForm({
    defaultValues: {
      patientId: initialPatientId,
      insuranceProvider: '',
      insurancePolicyNumber: '',
      policyHolderName: '',
      requestedProcedure: '',
      reasonForRequest: '',
      estimatedCost: '',
      requestDate: getTodayIsoDate(),
      additionalNotes: '',
    },
  });

  const watchedPatientId = watch('patientId');
  const selectedPatient = patients.find((p) => String(p.id) === String(watchedPatientId));

  useEffect(() => {
    patientService
      .getPatients({ page: 1, pageSize: 50, sortBy: 'name', sortDir: 'asc' })
      .then((data) => {
        setPatients(data.items || []);
        if (initialPatientId) {
          setValue('patientId', initialPatientId);
        }
      })
      .catch(() => {
        showError('Unable to load registered patients for selection.');
      })
      .finally(() => setLoadingPatients(false));
  }, [initialPatientId, setValue, showError]);

  const fetchRequests = useCallback(async () => {
    setLoadingList(true);
    setListError('');
    try {
      const data = await preAuthorizationService.getPreAuthorizations({
        page,
        pageSize: 8,
        search: searchText,
      });
      setRequests(data.items || []);
      setTotalCount(data.totalCount || 0);
      setTotalPages(data.totalPages || 0);
    } catch (err) {
      setListError(getApiErrorMessage(err, 'Failed to load pre-authorization requests.'));
    } finally {
      setLoadingList(false);
    }
  }, [page, searchText]);

  useEffect(() => {
    fetchRequests();
  }, [fetchRequests]);

  const onSubmit = async (values) => {
    try {
      const created = await preAuthorizationService.createPreAuthorization(values, files);
      showSuccess(`Pre-authorization submitted! Request #: ${created.requestNumber}`);
      reset({
        patientId: '',
        insuranceProvider: '',
        insurancePolicyNumber: '',
        policyHolderName: '',
        requestedProcedure: '',
        reasonForRequest: '',
        estimatedCost: '',
        requestDate: getTodayIsoDate(),
        additionalNotes: '',
      });
      setFiles([]);
      setPage(1);
      fetchRequests();
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to submit pre-authorization request.'));
    }
  };

  const handleDownloadDoc = async (preAuthId, doc) => {
    try {
      await preAuthorizationService.downloadDocument(preAuthId, doc.id, doc.originalFileName);
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to download document.'));
    }
  };

  const inputClass = (hasError) =>
    `w-full px-3.5 py-2 rounded-lg border text-sm bg-white focus:outline-none focus:ring-2 ${
      hasError
        ? 'border-red-300 focus:ring-red-200 focus:border-red-500'
        : 'border-slate-300 focus:ring-blue-100 focus:border-blue-500'
    }`;

  return (
    <div className="space-y-8">
      {/* Header */}
      <div className="flex items-center gap-3">
        <div className="w-10 h-10 rounded-xl bg-blue-50 text-blue-600 flex items-center justify-center">
          <FileCheck2 className="w-5 h-5" />
        </div>
        <div>
          <h2 className="text-lg font-bold text-slate-900">Patient Pre-Authorization</h2>
          <p className="text-sm text-slate-500">
            Initiate an insurance pre-authorization request for a registered patient and track submitted requests.
          </p>
        </div>
      </div>

      {/* Submission Form */}
      <form
        onSubmit={handleSubmit(onSubmit)}
        className="bg-white border border-slate-200 rounded-xl p-5 sm:p-6 shadow-xs space-y-5"
        noValidate
      >
        <h3 className="text-sm font-semibold uppercase tracking-wider text-blue-700">
          Initiate Pre-Authorization Request
        </h3>

        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
          <div className="md:col-span-2">
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Select Existing Patient <span className="text-red-500">*</span>
            </label>
            <select
              disabled={loadingPatients}
              className={inputClass(errors.patientId)}
              {...register('patientId', { required: 'Please select an existing patient.' })}
            >
              <option value="">
                {loadingPatients ? 'Loading patients...' : '-- Select registered patient --'}
              </option>
              {patients.map((p) => (
                <option key={p.id} value={p.id}>
                  {p.patientCode} — {p.fullName} ({p.phoneNumber})
                </option>
              ))}
            </select>
            {errors.patientId && (
              <p className="text-xs text-red-600 mt-1">{errors.patientId.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">Patient ID</label>
            <input
              type="text"
              readOnly
              value={selectedPatient ? selectedPatient.patientCode : ''}
              placeholder="Auto-filled on selection"
              className="w-full px-3.5 py-2 rounded-lg border border-slate-200 bg-slate-50 font-mono text-sm text-slate-600"
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Insurance Provider <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              placeholder="e.g., BlueCross BlueShield"
              className={inputClass(errors.insuranceProvider)}
              {...register('insuranceProvider', {
                required: 'Insurance provider is required.',
                minLength: { value: 2, message: 'Must be at least 2 characters.' },
              })}
            />
            {errors.insuranceProvider && (
              <p className="text-xs text-red-600 mt-1">{errors.insuranceProvider.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Insurance Policy Number <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              placeholder="e.g., POL-8839201"
              className={inputClass(errors.insurancePolicyNumber)}
              {...register('insurancePolicyNumber', {
                required: 'Insurance policy number is required.',
                minLength: { value: 3, message: 'Must be at least 3 characters.' },
              })}
            />
            {errors.insurancePolicyNumber && (
              <p className="text-xs text-red-600 mt-1">{errors.insurancePolicyNumber.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Policy Holder Name <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              placeholder="e.g., Maya Lin"
              className={inputClass(errors.policyHolderName)}
              {...register('policyHolderName', {
                required: 'Policy holder name is required.',
                minLength: { value: 2, message: 'Must be at least 2 characters.' },
              })}
            />
            {errors.policyHolderName && (
              <p className="text-xs text-red-600 mt-1">{errors.policyHolderName.message}</p>
            )}
          </div>

          <div className="md:col-span-2">
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Requested Procedure / Service <span className="text-red-500">*</span>
            </label>
            <input
              type="text"
              placeholder="e.g., MRI Lumbar Spine (Without Contrast)"
              className={inputClass(errors.requestedProcedure)}
              {...register('requestedProcedure', {
                required: 'Requested procedure or service is required.',
                minLength: { value: 3, message: 'Must be at least 3 characters.' },
              })}
            />
            {errors.requestedProcedure && (
              <p className="text-xs text-red-600 mt-1">{errors.requestedProcedure.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Estimated Cost (USD) <span className="text-red-500">*</span>
            </label>
            <input
              type="number"
              step="0.01"
              min="0.01"
              placeholder="e.g., 1450.00"
              className={inputClass(errors.estimatedCost)}
              {...register('estimatedCost', {
                required: 'Estimated cost is required.',
                validate: (val) => Number(val) > 0 || 'Estimated cost must be greater than zero.',
              })}
            />
            {errors.estimatedCost && (
              <p className="text-xs text-red-600 mt-1">{errors.estimatedCost.message}</p>
            )}
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Request Date <span className="text-red-500">*</span>
            </label>
            <input
              type="date"
              className={inputClass(errors.requestDate)}
              {...register('requestDate', { required: 'Request date is required.' })}
            />
            {errors.requestDate && (
              <p className="text-xs text-red-600 mt-1">{errors.requestDate.message}</p>
            )}
          </div>

          <div className="md:col-span-2">
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Reason for Request <span className="text-red-500">*</span>
            </label>
            <textarea
              rows={2}
              placeholder="Clinical indication or reason for pre-authorization..."
              className={inputClass(errors.reasonForRequest)}
              {...register('reasonForRequest', {
                required: 'Reason for request is required.',
                minLength: { value: 5, message: 'Please provide at least 5 characters.' },
              })}
            />
            {errors.reasonForRequest && (
              <p className="text-xs text-red-600 mt-1">{errors.reasonForRequest.message}</p>
            )}
          </div>

          <div className="md:col-span-2">
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Additional Notes <span className="text-xs text-slate-400">(Optional)</span>
            </label>
            <input
              type="text"
              placeholder="Any optional front desk notes..."
              className={inputClass(false)}
              {...register('additionalNotes')}
            />
          </div>

          <div>
            <label className="block text-sm font-medium text-slate-700 mb-1">
              Supporting Documents <span className="text-xs text-slate-400">(Optional)</span>
            </label>
            <label className="flex items-center gap-2 px-3.5 py-2 rounded-lg border border-slate-300 text-sm text-slate-600 hover:bg-slate-50 cursor-pointer">
              <Paperclip className="w-4 h-4 text-blue-600 shrink-0" />
              <span className="truncate">
                {files.length > 0 ? `${files.length} file(s) selected` : 'Attach PDF/Image/TXT'}
              </span>
              <input
                type="file"
                multiple
                accept=".pdf,.png,.jpg,.jpeg,.txt"
                className="hidden"
                onChange={(e) => setFiles(Array.from(e.target.files || []))}
              />
            </label>
          </div>
        </div>

        <div className="flex items-center justify-between pt-2 border-t border-slate-100">
          <p className="text-xs text-slate-500">
            Initial status will be recorded as <strong>Pending</strong>.
          </p>
          <button
            type="submit"
            disabled={isSubmitting}
            className="inline-flex items-center gap-2 px-5 py-2.5 rounded-lg bg-blue-600 text-white text-sm font-semibold hover:bg-blue-700 disabled:opacity-60 transition-colors cursor-pointer"
          >
            {isSubmitting ? (
              <>
                <Loader2 className="w-4 h-4 animate-spin" />
                Submitting...
              </>
            ) : (
              <>
                <Send className="w-4 h-4" />
                Submit Request
              </>
            )}
          </button>
        </div>
      </form>

      {/* Submitted Requests Table */}
      <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
        <div className="px-5 py-4 border-b border-slate-200 flex flex-col sm:flex-row sm:items-center justify-between gap-3">
          <div>
            <h3 className="text-base font-semibold text-slate-900">
              Submitted Pre-Authorization Requests
            </h3>
            <p className="text-xs text-slate-500">View request status and attached documents</p>
          </div>

          <div className="relative w-full sm:w-72">
            <Search className="w-4 h-4 text-slate-400 absolute left-3 top-1/2 -translate-y-1/2" />
            <input
              type="text"
              value={searchText}
              onChange={(e) => {
                setSearchText(e.target.value);
                setPage(1);
              }}
              placeholder="Search request #, patient, procedure..."
              className="w-full pl-9 pr-3 py-1.5 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-blue-100 focus:border-blue-500"
            />
          </div>
        </div>

        {loadingList ? (
          <LoadingSpinner label="Loading pre-authorization requests..." />
        ) : listError ? (
          <div className="p-5">
            <ErrorState title="Error Loading Requests" message={listError} onRetry={fetchRequests} />
          </div>
        ) : requests.length === 0 ? (
          <div className="p-6">
            <EmptyState
              icon={FileCheck2}
              title="No pre-authorization requests yet"
              description="Submit a pre-authorization request using the form above."
            />
          </div>
        ) : (
          <>
            <div className="overflow-x-auto">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                  <tr>
                    <th className="px-5 py-3 font-semibold">Request #</th>
                    <th className="px-5 py-3 font-semibold">Patient</th>
                    <th className="px-5 py-3 font-semibold">Insurance</th>
                    <th className="px-5 py-3 font-semibold">Procedure</th>
                    <th className="px-5 py-3 font-semibold">Est. Cost</th>
                    <th className="px-5 py-3 font-semibold">Status</th>
                    <th className="px-5 py-3 font-semibold text-right">Details</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {requests.map((req) => (
                    <tr key={req.id} className="hover:bg-slate-50/70">
                      <td className="px-5 py-3.5 font-mono text-xs font-semibold text-blue-700">
                        {req.requestNumber}
                      </td>
                      <td className="px-5 py-3.5">
                        <p className="font-medium text-slate-900">{req.patientName}</p>
                        <p className="text-xs text-slate-500 font-mono">{req.patientCode}</p>
                      </td>
                      <td className="px-5 py-3.5 text-slate-600">
                        <p>{req.insuranceProvider}</p>
                        <p className="text-xs text-slate-400">{req.insurancePolicyNumber}</p>
                      </td>
                      <td className="px-5 py-3.5 text-slate-800 max-w-xs truncate">
                        {req.requestedProcedure}
                      </td>
                      <td className="px-5 py-3.5 font-medium text-slate-800">
                        ${Number(req.estimatedCost).toLocaleString(undefined, { minimumFractionDigits: 2 })}
                      </td>
                      <td className="px-5 py-3.5">
                        <StatusBadge status={req.status} />
                      </td>
                      <td className="px-5 py-3.5 text-right">
                        <button
                          type="button"
                          onClick={() => setSelectedRequest(req)}
                          className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-blue-600 hover:bg-blue-50 cursor-pointer"
                        >
                          <Eye className="w-3.5 h-3.5" />
                          View
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination
              page={page}
              totalPages={totalPages}
              totalCount={totalCount}
              pageSize={8}
              onPageChange={setPage}
            />
          </>
        )}
      </div>

      {/* Request Details Modal */}
      {selectedRequest && (
        <div className="fixed inset-0 z-50 bg-slate-900/50 flex items-center justify-center p-4">
          <div className="bg-white rounded-2xl border border-slate-200 max-w-2xl w-full shadow-xl overflow-hidden">
            <div className="px-6 py-4 border-b border-slate-200 flex items-center justify-between">
              <div>
                <p className="font-mono text-xs font-semibold text-blue-700">
                  {selectedRequest.requestNumber}
                </p>
                <h3 className="text-lg font-bold text-slate-900">Pre-Authorization Details</h3>
              </div>
              <button
                type="button"
                onClick={() => setSelectedRequest(null)}
                className="p-1.5 rounded-lg text-slate-400 hover:text-slate-700 hover:bg-slate-100 cursor-pointer"
              >
                <X className="w-5 h-5" />
              </button>
            </div>

            <div className="p-6 space-y-4 text-sm max-h-[75vh] overflow-y-auto">
              <div className="flex items-center justify-between">
                <StatusBadge status={selectedRequest.status} />
                <span className="text-xs text-slate-500">
                  Submitted {formatDateTime(selectedRequest.createdAt)}
                </span>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 bg-slate-50 p-4 rounded-xl border border-slate-200">
                <div>
                  <p className="text-xs text-slate-500">Patient</p>
                  <p className="font-semibold text-slate-900">
                    {selectedRequest.patientName} ({selectedRequest.patientCode})
                  </p>
                </div>
                <div>
                  <p className="text-xs text-slate-500">Request Date</p>
                  <p className="font-semibold text-slate-900">
                    {formatDate(selectedRequest.requestDate)}
                  </p>
                </div>
                <div>
                  <p className="text-xs text-slate-500">Insurance Provider</p>
                  <p className="font-semibold text-slate-900">{selectedRequest.insuranceProvider}</p>
                </div>
                <div>
                  <p className="text-xs text-slate-500">Policy Number / Holder</p>
                  <p className="font-semibold text-slate-900">
                    {selectedRequest.insurancePolicyNumber} · {selectedRequest.policyHolderName}
                  </p>
                </div>
              </div>

              <div>
                <p className="text-xs text-slate-500">Requested Procedure / Service</p>
                <p className="font-semibold text-slate-900 mt-0.5">
                  {selectedRequest.requestedProcedure}
                </p>
              </div>

              <div>
                <p className="text-xs text-slate-500">Estimated Cost</p>
                <p className="font-semibold text-slate-900 mt-0.5">
                  ${Number(selectedRequest.estimatedCost).toLocaleString(undefined, { minimumFractionDigits: 2 })}
                </p>
              </div>

              <div>
                <p className="text-xs text-slate-500">Reason for Request</p>
                <p className="text-slate-700 mt-0.5">{selectedRequest.reasonForRequest}</p>
              </div>

              {selectedRequest.additionalNotes && (
                <div>
                  <p className="text-xs text-slate-500">Additional Notes</p>
                  <p className="text-slate-700 mt-0.5">{selectedRequest.additionalNotes}</p>
                </div>
              )}

              <div>
                <p className="text-xs text-slate-500 mb-2">Supporting Documents</p>
                {!selectedRequest.documents?.length ? (
                  <p className="text-xs text-slate-400">No supporting documents attached.</p>
                ) : (
                  <div className="space-y-2">
                    {selectedRequest.documents.map((doc) => (
                      <div
                        key={doc.id}
                        className="flex items-center justify-between px-3 py-2 rounded-lg border border-slate-200 bg-slate-50"
                      >
                        <span className="text-xs font-medium text-slate-700 truncate">
                          {doc.originalFileName} ({Math.max(1, Math.round(doc.fileSizeBytes / 1024))} KB)
                        </span>
                        <button
                          type="button"
                          onClick={() => handleDownloadDoc(selectedRequest.id, doc)}
                          className="inline-flex items-center gap-1 text-xs font-semibold text-blue-600 hover:text-blue-700 cursor-pointer"
                        >
                          <Download className="w-3.5 h-3.5" />
                          Download
                        </button>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
