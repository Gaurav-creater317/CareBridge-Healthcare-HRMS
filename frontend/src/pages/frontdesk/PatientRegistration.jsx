import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { UserPlus } from 'lucide-react';
import PatientForm from '../../components/forms/PatientForm';
import patientService from '../../services/patientService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';

export default function PatientRegistration() {
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [serverError, setServerError] = useState('');
  const navigate = useNavigate();
  const { showSuccess, showError } = useToast();

  const handleSubmit = async (formData) => {
    setIsSubmitting(true);
    setServerError('');
    try {
      const payload = {
        ...formData,
        bloodGroup: formData.bloodGroup || null,
      };
      const created = await patientService.createPatient(payload);
      showSuccess(`Patient registered successfully! Assigned ID: ${created.patientCode}`);
      navigate(`/frontdesk/patients/${created.id}`);
    } catch (error) {
      const msg = getApiErrorMessage(error, 'Failed to register patient.');
      setServerError(msg);
      showError(msg);
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div className="space-y-6">
      <div className="flex items-start justify-between gap-4">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-blue-50 text-blue-600 flex items-center justify-center">
            <UserPlus className="w-5 h-5" />
          </div>
          <div>
            <h2 className="text-lg font-bold text-slate-900">Manual Patient Registration</h2>
            <p className="text-sm text-slate-500">
              Enter complete demographic details to generate a unique Patient ID and save to SQL Server.
            </p>
          </div>
        </div>
      </div>

      {serverError && (
        <div className="p-4 rounded-xl bg-red-50 border border-red-200 text-sm text-red-800">
          {serverError}
        </div>
      )}

      <PatientForm
        onSubmit={handleSubmit}
        isSubmitting={isSubmitting}
        submitLabel="Register Patient"
      />
    </div>
  );
}
