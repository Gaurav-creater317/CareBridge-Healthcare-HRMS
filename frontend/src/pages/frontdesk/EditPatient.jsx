import { useCallback, useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { ArrowLeft, Pencil } from 'lucide-react';
import PatientForm from '../../components/forms/PatientForm';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import ErrorState from '../../components/common/ErrorState';
import patientService from '../../services/patientService';
import { getApiErrorMessage } from '../../services/api';
import useToast from '../../hooks/useToast';

export default function EditPatient() {
  const { id } = useParams();
  const navigate = useNavigate();
  const { showSuccess, showError } = useToast();

  const [patient, setPatient] = useState(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [isSubmitting, setIsSubmitting] = useState(false);

  const loadPatient = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await patientService.getPatientById(id);
      setPatient(data);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load patient details for editing.'));
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    loadPatient();
  }, [loadPatient]);

  const handleUpdate = async (formData) => {
    setIsSubmitting(true);
    try {
      const payload = {
        ...formData,
        bloodGroup: formData.bloodGroup || null,
      };
      await patientService.updatePatient(id, payload);
      showSuccess('Patient demographics updated successfully.');
      navigate(`/frontdesk/patients/${id}`);
    } catch (err) {
      showError(getApiErrorMessage(err, 'Failed to update patient demographics.'));
    } finally {
      setIsSubmitting(false);
    }
  };

  if (loading) {
    return <LoadingSpinner label="Loading patient record..." />;
  }

  if (error || !patient) {
    return (
      <ErrorState
        title="Unable to Edit Patient"
        message={error || 'Patient not found.'}
        onRetry={loadPatient}
      />
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div className="flex items-center gap-3">
          <div className="w-10 h-10 rounded-xl bg-blue-50 text-blue-600 flex items-center justify-center">
            <Pencil className="w-5 h-5" />
          </div>
          <div>
            <h2 className="text-lg font-bold text-slate-900">
              Edit Patient: {patient.fullName}
            </h2>
            <p className="text-xs font-mono text-blue-700">Patient ID: {patient.patientCode}</p>
          </div>
        </div>

        <Link
          to={`/frontdesk/patients/${id}`}
          className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-600 hover:text-blue-600"
        >
          <ArrowLeft className="w-4 h-4" />
          Back to Profile
        </Link>
      </div>

      <PatientForm
        initialValues={{
          firstName: patient.firstName,
          lastName: patient.lastName,
          dateOfBirth: patient.dateOfBirth,
          gender: patient.gender,
          phoneNumber: patient.phoneNumber,
          email: patient.email,
          address: patient.address,
          city: patient.city,
          state: patient.state,
          postalCode: patient.postalCode,
          bloodGroup: patient.bloodGroup || '',
          emergencyContactName: patient.emergencyContactName,
          emergencyContactNumber: patient.emergencyContactNumber,
        }}
        onSubmit={handleUpdate}
        isSubmitting={isSubmitting}
        submitLabel="Update Demographics"
        onCancel={() => navigate(`/frontdesk/patients/${id}`)}
      />
    </div>
  );
}
