import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import {
  Sparkles,
  Upload,
  FileText,
  Info,
  Loader2,
  Download,
  Bot,
  AlertTriangle,
  CheckCircle2,
} from 'lucide-react';
import PatientForm from '../../components/forms/PatientForm';
import patientService from '../../services/patientService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';

const SAMPLE_INTAKE_TEXT = `First Name: Jordan
Last Name: Alvarez
Date of Birth: 1994-03-22
Gender: Male
Phone Number: 555-0164
Email: jordan.alvarez.synthetic@example.test
Address: 308 Willow Creek Ln
City: Boston
State: MA
Postal Code: 02108
Blood Group: O-
Emergency Contact Name: Lucia Alvarez
Emergency Contact Number: 555-0165
`;

export default function AIRegistration() {
  const [selectedFile, setSelectedFile] = useState(null);
  const [extracting, setExtracting] = useState(false);
  const [extractionResult, setExtractionResult] = useState(null);
  const [isSaving, setIsSaving] = useState(false);
  const [errorMsg, setErrorMsg] = useState('');

  const { showSuccess, showError } = useToast();
  const navigate = useNavigate();

  const handleDownloadSample = () => {
    const blob = new Blob([SAMPLE_INTAKE_TEXT], { type: 'text/plain;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = 'sample-patient-intake.txt';
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
  };

  const handleExtract = async (e) => {
    e.preventDefault();
    if (!selectedFile) {
      showError('Please choose a document file before extracting.');
      return;
    }

    setExtracting(true);
    setErrorMsg('');
    try {
      const result = await patientService.extractFromDocument(selectedFile);
      setExtractionResult(result);
      showSuccess('Document processed. Please review and confirm the extracted fields below.');
    } catch (error) {
      const msg = getApiErrorMessage(error, 'Failed to extract patient details from document.');
      setErrorMsg(msg);
      showError(msg);
    } finally {
      setExtracting(false);
    }
  };

  const handleConfirmSave = async (formData) => {
    setIsSaving(true);
    setErrorMsg('');
    try {
      const payload = {
        ...formData,
        bloodGroup: formData.bloodGroup || null,
      };
      const created = await patientService.createPatient(payload);
      showSuccess(`Patient confirmed and registered! ID: ${created.patientCode}`);
      navigate(`/frontdesk/patients/${created.id}`);
    } catch (error) {
      const msg = getApiErrorMessage(error, 'Failed to save patient registration.');
      setErrorMsg(msg);
      showError(msg);
    } finally {
      setIsSaving(false);
    }
  };

  const extractedFormValues = extractionResult
    ? {
        firstName: extractionResult.firstName || '',
        lastName: extractionResult.lastName || '',
        dateOfBirth: extractionResult.dateOfBirth || '',
        gender: extractionResult.gender || '',
        phoneNumber: extractionResult.phoneNumber || '',
        email: extractionResult.email || '',
        address: extractionResult.address || '',
        city: extractionResult.city || '',
        state: extractionResult.state || '',
        postalCode: extractionResult.postalCode || '',
        bloodGroup: extractionResult.bloodGroup || '',
        emergencyContactName: extractionResult.emergencyContactName || '',
        emergencyContactNumber: extractionResult.emergencyContactNumber || '',
      }
    : null;

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-sky-50 text-sky-600 flex items-center justify-center">
            <Sparkles className="w-5 h-5" />
          </div>
          <div>
            <h2 className="text-lg font-bold text-slate-900">AI-Assisted Patient Registration</h2>
            <p className="text-sm text-slate-500">
              Upload an intake document to auto-populate fields, then review and confirm before saving.
            </p>
          </div>
        </div>

        <button
          type="button"
          onClick={handleDownloadSample}
          className="inline-flex items-center gap-2 px-3.5 py-2 rounded-lg border border-slate-300 bg-white text-slate-700 text-xs font-semibold hover:bg-slate-50 transition-colors cursor-pointer self-start sm:self-auto"
        >
          <Download className="w-4 h-4 text-blue-600" />
          Download Synthetic Sample (.txt)
        </button>
      </div>

      <form
        onSubmit={handleExtract}
        className="bg-white border border-slate-200 rounded-xl p-5 sm:p-6 shadow-xs space-y-4"
      >
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
          <div className="flex-1">
            <label className="block text-sm font-semibold text-slate-800 mb-1.5">
              Step 1: Upload Patient Document
            </label>
            <p className="text-xs text-slate-500 mb-3">
              Supported formats: <code>.png</code>, <code>.jpg</code>, <code>.jpeg</code> (Groq Vision OCR),{' '}
              <code>.txt</code>, <code>.json</code>, <code>.csv</code>, or text-based <code>.pdf</code> (Groq LLM extraction). Falls back locally if no Groq API key is configured. Max 5 MB.
            </p>
            <label className="flex items-center justify-center gap-3 px-4 py-6 rounded-xl border-2 border-dashed border-slate-300 hover:border-blue-400 bg-slate-50/60 cursor-pointer transition-colors">
              <Upload className="w-5 h-5 text-blue-600 shrink-0" />
              <span className="text-sm text-slate-700 font-medium">
                {selectedFile ? selectedFile.name : 'Choose a synthetic patient intake document...'}
              </span>
              <input
                type="file"
                accept=".txt,.json,.csv,.pdf,.png,.jpg,.jpeg"
                className="hidden"
                onChange={(e) => setSelectedFile(e.target.files?.[0] || null)}
              />
            </label>
          </div>
        </div>

        <div className="flex items-center justify-end">
          <button
            type="submit"
            disabled={!selectedFile || extracting}
            className="inline-flex items-center gap-2 px-5 py-2.5 rounded-lg bg-blue-600 text-white text-sm font-semibold hover:bg-blue-700 disabled:opacity-50 disabled:cursor-not-allowed transition-colors cursor-pointer"
          >
            {extracting ? (
              <>
                <Loader2 className="w-4 h-4 animate-spin" />
                Extracting Fields...
              </>
            ) : (
              <>
                <FileText className="w-4 h-4" />
                Extract Patient Details
              </>
            )}
          </button>
        </div>
      </form>

      {errorMsg && (
        <div className="p-4 rounded-xl bg-red-50 border border-red-200 text-sm text-red-800">
          {errorMsg}
        </div>
      )}

      {extractionResult && (
        <div className="space-y-4">
          <div
            className={`flex items-start gap-3 p-4 rounded-xl border text-sm ${
              extractionResult.isFallbackMode
                ? 'bg-amber-50 border-amber-200 text-amber-900'
                : 'bg-emerald-50 border-emerald-200 text-emerald-900'
            }`}
          >
            {extractionResult.isFallbackMode ? (
              <Info className="w-5 h-5 shrink-0 mt-0.5" />
            ) : (
              <Bot className="w-5 h-5 shrink-0 mt-0.5 text-emerald-700" />
            )}
            <div className="flex-1">
              <p className="font-semibold">{extractionResult.extractionMethod}</p>
              <p className="mt-0.5 text-xs leading-relaxed">{extractionResult.notice}</p>
              {extractionResult.agentSummary && (
                <p className="mt-1.5 text-xs font-medium">
                  Agent Summary: {extractionResult.agentSummary}
                </p>
              )}
            </div>
          </div>

          {extractionResult.agentSteps?.length > 0 && (
            <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs">
              <p className="text-xs font-semibold uppercase tracking-wider text-slate-500 mb-2.5 flex items-center gap-1.5">
                <Bot className="w-4 h-4 text-blue-600" />
                AI Agent Pipeline Steps
              </p>
              <ul className="space-y-1.5">
                {extractionResult.agentSteps.map((step, index) => (
                  <li key={index} className="flex items-start gap-2 text-xs text-slate-700">
                    <CheckCircle2 className="w-3.5 h-3.5 text-blue-600 shrink-0 mt-0.5" />
                    <span>{step}</span>
                  </li>
                ))}
              </ul>
            </div>
          )}

          {extractionResult.isPotentialDuplicate && extractionResult.duplicateWarning && (
            <div className="flex items-start gap-3 p-4 rounded-xl border bg-red-50 border-red-200 text-red-900 text-sm">
              <AlertTriangle className="w-5 h-5 shrink-0 mt-0.5 text-red-600" />
              <div>
                <p className="font-semibold">Potential Duplicate Detected in SQL Server</p>
                <p className="text-xs mt-0.5">{extractionResult.duplicateWarning}</p>
              </div>
            </div>
          )}

          {extractionResult.missingFields?.length > 0 && (
            <div className="p-3.5 rounded-xl border bg-amber-50 border-amber-200 text-amber-900 text-xs">
              <strong>Missing Required Fields:</strong> {extractionResult.missingFields.join(', ')}. Please fill these manually before confirming.
            </div>
          )}

          <div className="bg-blue-50/50 border border-blue-100 rounded-xl px-4 py-3 text-xs font-medium text-blue-800">
            Step 2: Review and edit the extracted information below, then click{' '}
            <strong>Confirm &amp; Register Patient</strong> to save to SQL Server.
          </div>

          <PatientForm
            initialValues={extractedFormValues}
            onSubmit={handleConfirmSave}
            isSubmitting={isSaving}
            submitLabel="Confirm & Register Patient"
          />
        </div>
      )}
    </div>
  );
}
