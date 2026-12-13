import { useCallback, useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import {
  ArrowLeft,
  Pencil,
  FileCheck2,
  Phone,
  Mail,
  MapPin,
  Calendar,
  Droplets,
  ShieldAlert,
} from 'lucide-react';
import patientService from '../../services/patientService';
import preAuthorizationService from '../../services/preAuthorizationService';
import { getApiErrorMessage } from '../../services/api';
import { formatDate, formatDateTime } from '../../utils/dateUtils';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import ErrorState from '../../components/common/ErrorState';
import StatusBadge from '../../components/common/StatusBadge';

export default function PatientDetails() {
  const { id } = useParams();
  const [patient, setPatient] = useState(null);
  const [preAuths, setPreAuths] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const loadDetails = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const [patientData, preAuthData] = await Promise.all([
        patientService.getPatientById(id),
        preAuthorizationService.getPreAuthorizations({ patientId: id, page: 1, pageSize: 10 }),
      ]);
      setPatient(patientData);
      setPreAuths(preAuthData.items || []);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load patient profile.'));
    } finally {
      setLoading(false);
    }
  }, [id]);

  useEffect(() => {
    loadDetails();
  }, [loadDetails]);

  if (loading) {
    return <LoadingSpinner label="Loading patient profile..." />;
  }

  if (error || !patient) {
    return (
      <ErrorState
        title="Patient Not Found"
        message={error || 'Unable to locate this patient record.'}
        onRetry={loadDetails}
      />
    );
  }

  return (
    <div className="space-y-6">
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <Link
          to="/frontdesk/patients"
          className="inline-flex items-center gap-1.5 text-sm font-medium text-slate-600 hover:text-blue-600"
        >
          <ArrowLeft className="w-4 h-4" />
          Back to Patient Demographics
        </Link>

        <div className="flex flex-wrap items-center gap-2.5">
          <Link
            to={`/frontdesk/preauthorization?patientId=${patient.id}`}
            className="inline-flex items-center gap-2 px-4 py-2 rounded-lg border border-blue-200 bg-blue-50 text-blue-700 text-sm font-semibold hover:bg-blue-100 transition-colors"
          >
            <FileCheck2 className="w-4 h-4" />
            New Pre-Authorization
          </Link>
          <Link
            to={`/frontdesk/patients/${patient.id}/edit`}
            className="inline-flex items-center gap-2 px-4 py-2 rounded-lg bg-blue-600 text-white text-sm font-semibold hover:bg-blue-700 transition-colors"
          >
            <Pencil className="w-4 h-4" />
            Edit Demographics
          </Link>
        </div>
      </div>

      {/* Patient Profile Header Card */}
      <div className="bg-white border border-slate-200 rounded-xl p-6 shadow-xs">
        <div className="flex flex-col md:flex-row md:items-center justify-between gap-4 pb-5 border-b border-slate-100">
          <div className="flex items-center gap-4">
            <div className="w-14 h-14 rounded-2xl bg-blue-600 text-white text-xl font-bold flex items-center justify-center shrink-0">
              {patient.firstName?.charAt(0)}
              {patient.lastName?.charAt(0)}
            </div>
            <div>
              <div className="flex flex-wrap items-center gap-2.5">
                <h2 className="text-xl font-bold text-slate-900">{patient.fullName}</h2>
                <span className="px-2.5 py-0.5 rounded-full bg-blue-50 text-blue-700 border border-blue-100 font-mono text-xs font-semibold">
                  {patient.patientCode}
                </span>
              </div>
              <p className="text-sm text-slate-500 mt-1">
                {patient.age} years old · {patient.gender} · Registered on {formatDate(patient.createdAt)}
              </p>
            </div>
          </div>
        </div>

        <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6 pt-5">
          <div className="space-y-3">
            <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">
              Core Demographics
            </h3>
            <div className="flex items-center gap-2.5 text-sm text-slate-700">
              <Calendar className="w-4 h-4 text-blue-600 shrink-0" />
              <span>
                DOB: <strong>{formatDate(patient.dateOfBirth)}</strong> ({patient.age} yrs)
              </span>
            </div>
            <div className="flex items-center gap-2.5 text-sm text-slate-700">
              <Droplets className="w-4 h-4 text-blue-600 shrink-0" />
              <span>
                Blood Group: <strong>{patient.bloodGroup || 'Not specified'}</strong>
              </span>
            </div>
          </div>

          <div className="space-y-3">
            <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">
              Contact & Address
            </h3>
            <div className="flex items-center gap-2.5 text-sm text-slate-700">
              <Phone className="w-4 h-4 text-blue-600 shrink-0" />
              <span>{patient.phoneNumber}</span>
            </div>
            <div className="flex items-center gap-2.5 text-sm text-slate-700">
              <Mail className="w-4 h-4 text-blue-600 shrink-0" />
              <span>{patient.email}</span>
            </div>
            <div className="flex items-start gap-2.5 text-sm text-slate-700">
              <MapPin className="w-4 h-4 text-blue-600 shrink-0 mt-0.5" />
              <span>
                {patient.address}, {patient.city}, {patient.state} {patient.postalCode}
              </span>
            </div>
          </div>

          <div className="space-y-3">
            <h3 className="text-xs font-semibold uppercase tracking-wider text-slate-400">
              Emergency Contact
            </h3>
            <div className="p-3.5 rounded-xl bg-slate-50 border border-slate-200 space-y-1.5">
              <div className="flex items-center gap-2 text-sm font-semibold text-slate-800">
                <ShieldAlert className="w-4 h-4 text-amber-600" />
                {patient.emergencyContactName}
              </div>
              <p className="text-sm text-slate-600 pl-6">{patient.emergencyContactNumber}</p>
            </div>
            <p className="text-xs text-slate-400">
              Last updated: {formatDateTime(patient.updatedAt)}
            </p>
          </div>
        </div>
      </div>

      {/* Patient Pre-Authorization History */}
      <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
        <div className="px-5 py-4 border-b border-slate-200 flex items-center justify-between">
          <div>
            <h3 className="text-base font-semibold text-slate-900">
              Pre-Authorization Requests
            </h3>
            <p className="text-xs text-slate-500">
              Insurance pre-authorization requests submitted for this patient
            </p>
          </div>
        </div>

        {preAuths.length === 0 ? (
          <div className="p-6 text-center text-sm text-slate-500">
            No pre-authorization requests submitted for this patient yet.
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-5 py-3 font-semibold">Request #</th>
                  <th className="px-5 py-3 font-semibold">Insurance Provider</th>
                  <th className="px-5 py-3 font-semibold">Procedure / Service</th>
                  <th className="px-5 py-3 font-semibold">Estimated Cost</th>
                  <th className="px-5 py-3 font-semibold">Request Date</th>
                  <th className="px-5 py-3 font-semibold">Status</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {preAuths.map((pa) => (
                  <tr key={pa.id}>
                    <td className="px-5 py-3 font-mono text-xs font-semibold text-blue-700">
                      {pa.requestNumber}
                    </td>
                    <td className="px-5 py-3 text-slate-700">{pa.insuranceProvider}</td>
                    <td className="px-5 py-3 font-medium text-slate-900">{pa.requestedProcedure}</td>
                    <td className="px-5 py-3 text-slate-700">
                      ${Number(pa.estimatedCost).toLocaleString(undefined, { minimumFractionDigits: 2 })}
                    </td>
                    <td className="px-5 py-3 text-slate-500">{formatDate(pa.requestDate)}</td>
                    <td className="px-5 py-3">
                      <StatusBadge status={pa.status} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}
