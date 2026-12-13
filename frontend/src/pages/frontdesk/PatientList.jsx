import { useCallback, useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  Search,
  UserPlus,
  Eye,
  Pencil,
  ArrowUpDown,
  Users,
  X,
} from 'lucide-react';
import patientService from '../../services/patientService';
import { getApiErrorMessage } from '../../services/api';
import useDebounce from '../../hooks/useDebounce';
import { formatDate } from '../../utils/dateUtils';
import LoadingSpinner from '../../components/common/LoadingSpinner';
import EmptyState from '../../components/common/EmptyState';
import ErrorState from '../../components/common/ErrorState';
import Pagination from '../../components/common/Pagination';

export default function PatientList() {
  const [patients, setPatients] = useState([]);
  const [totalCount, setTotalCount] = useState(0);
  const [totalPages, setTotalPages] = useState(0);
  const [page, setPage] = useState(1);
  const pageSize = 10;

  const [searchInput, setSearchInput] = useState('');
  const debouncedSearch = useDebounce(searchInput, 300);

  const [sortBy, setSortBy] = useState('createdAt');
  const [sortDir, setSortDir] = useState('desc');

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');

  const fetchPatients = useCallback(async () => {
    setLoading(true);
    setError('');
    try {
      const data = await patientService.getPatients({
        page,
        pageSize,
        search: debouncedSearch,
        sortBy,
        sortDir,
      });
      setPatients(data.items || []);
      setTotalCount(data.totalCount || 0);
      setTotalPages(data.totalPages || 0);
    } catch (err) {
      setError(getApiErrorMessage(err, 'Failed to load patient records.'));
    } finally {
      setLoading(false);
    }
  }, [page, pageSize, debouncedSearch, sortBy, sortDir]);

  useEffect(() => {
    fetchPatients();
  }, [fetchPatients]);

  const handleSearchChange = (e) => {
    setSearchInput(e.target.value);
    setPage(1);
  };

  const toggleSort = (field) => {
    if (sortBy === field) {
      setSortDir((prev) => (prev === 'asc' ? 'desc' : 'asc'));
    } else {
      setSortBy(field);
      setSortDir('asc');
    }
    setPage(1);
  };

  return (
    <div className="space-y-5">
      {/* Header & Controls */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
        <div>
          <h2 className="text-lg font-bold text-slate-900">Patient Demographics</h2>
          <p className="text-sm text-slate-500">
            Search by Patient ID, name, or phone number and manage demographic records.
          </p>
        </div>
        <Link
          to="/frontdesk/register"
          className="inline-flex items-center gap-2 px-4 py-2.5 rounded-lg bg-blue-600 text-white text-sm font-semibold hover:bg-blue-700 transition-colors self-start sm:self-auto"
        >
          <UserPlus className="w-4 h-4" />
          New Patient
        </Link>
      </div>

      {/* Search & Sort Bar */}
      <div className="bg-white border border-slate-200 rounded-xl p-4 shadow-xs flex flex-col md:flex-row items-stretch md:items-center gap-3">
        <div className="relative flex-1">
          <Search className="w-4 h-4 text-slate-400 absolute left-3.5 top-1/2 -translate-y-1/2" />
          <input
            type="text"
            value={searchInput}
            onChange={handleSearchChange}
            placeholder="Search by Patient ID (e.g., PAT-2026-0001), name, or phone number..."
            className="w-full pl-10 pr-9 py-2 rounded-lg border border-slate-300 text-sm focus:outline-none focus:ring-2 focus:ring-blue-100 focus:border-blue-500"
          />
          {searchInput && (
            <button
              type="button"
              onClick={() => {
                setSearchInput('');
                setPage(1);
              }}
              className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600 cursor-pointer"
              aria-label="Clear search"
            >
              <X className="w-4 h-4" />
            </button>
          )}
        </div>

        <div className="flex items-center gap-2">
          <label className="text-xs font-medium text-slate-500 whitespace-nowrap">Sort by:</label>
          <select
            value={`${sortBy}:${sortDir}`}
            onChange={(e) => {
              const [field, dir] = e.target.value.split(':');
              setSortBy(field);
              setSortDir(dir);
              setPage(1);
            }}
            className="px-3 py-2 rounded-lg border border-slate-300 text-sm bg-white focus:outline-none focus:ring-2 focus:ring-blue-100 focus:border-blue-500"
          >
            <option value="createdAt:desc">Newest Registered</option>
            <option value="createdAt:asc">Oldest Registered</option>
            <option value="name:asc">Name (A-Z)</option>
            <option value="name:desc">Name (Z-A)</option>
            <option value="patientCode:asc">Patient ID (Asc)</option>
            <option value="patientCode:desc">Patient ID (Desc)</option>
          </select>
        </div>
      </div>

      {/* Results Table */}
      {loading ? (
        <LoadingSpinner label="Loading patient directory..." />
      ) : error ? (
        <ErrorState title="Could not load patients" message={error} onRetry={fetchPatients} />
      ) : patients.length === 0 ? (
        <EmptyState
          icon={Users}
          title={debouncedSearch ? 'No matching patients found' : 'No registered patients'}
          description={
            debouncedSearch
              ? `No patient records matched "${debouncedSearch}". Try a different Patient ID, name, or phone number.`
              : 'Get started by registering a patient.'
          }
          action={
            debouncedSearch ? (
              <button
                type="button"
                onClick={() => setSearchInput('')}
                className="px-4 py-2 rounded-lg border border-slate-300 text-sm font-medium text-slate-700 hover:bg-slate-50 cursor-pointer"
              >
                Clear Search
              </button>
            ) : null
          }
        />
      ) : (
        <div className="bg-white border border-slate-200 rounded-xl shadow-xs overflow-hidden">
          <div className="overflow-x-auto">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-50 border-b border-slate-200 text-xs uppercase text-slate-500">
                <tr>
                  <th className="px-5 py-3.5 font-semibold">
                    <button
                      type="button"
                      onClick={() => toggleSort('patientCode')}
                      className="inline-flex items-center gap-1 hover:text-slate-800 cursor-pointer"
                    >
                      Patient ID
                      <ArrowUpDown className="w-3.5 h-3.5" />
                    </button>
                  </th>
                  <th className="px-5 py-3.5 font-semibold">
                    <button
                      type="button"
                      onClick={() => toggleSort('name')}
                      className="inline-flex items-center gap-1 hover:text-slate-800 cursor-pointer"
                    >
                      Full Name
                      <ArrowUpDown className="w-3.5 h-3.5" />
                    </button>
                  </th>
                  <th className="px-5 py-3.5 font-semibold">Age / Gender</th>
                  <th className="px-5 py-3.5 font-semibold">Phone</th>
                  <th className="px-5 py-3.5 font-semibold">Email</th>
                  <th className="px-5 py-3.5 font-semibold">
                    <button
                      type="button"
                      onClick={() => toggleSort('createdAt')}
                      className="inline-flex items-center gap-1 hover:text-slate-800 cursor-pointer"
                    >
                      Registered
                      <ArrowUpDown className="w-3.5 h-3.5" />
                    </button>
                  </th>
                  <th className="px-5 py-3.5 font-semibold text-right">Actions</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {patients.map((patient) => (
                  <tr key={patient.id} className="hover:bg-slate-50/80 transition-colors">
                    <td className="px-5 py-3.5 font-mono text-xs font-semibold text-blue-700">
                      {patient.patientCode}
                    </td>
                    <td className="px-5 py-3.5 font-medium text-slate-900">{patient.fullName}</td>
                    <td className="px-5 py-3.5 text-slate-600">
                      {patient.age} yrs · {patient.gender}
                    </td>
                    <td className="px-5 py-3.5 text-slate-600">{patient.phoneNumber}</td>
                    <td className="px-5 py-3.5 text-slate-600">{patient.email}</td>
                    <td className="px-5 py-3.5 text-slate-500 text-xs">
                      {formatDate(patient.createdAt)}
                    </td>
                    <td className="px-5 py-3.5 text-right">
                      <div className="inline-flex items-center gap-1.5">
                        <Link
                          to={`/frontdesk/patients/${patient.id}`}
                          className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-blue-600 hover:bg-blue-50"
                        >
                          <Eye className="w-3.5 h-3.5" />
                          View
                        </Link>
                        <Link
                          to={`/frontdesk/patients/${patient.id}/edit`}
                          className="inline-flex items-center gap-1 px-2.5 py-1.5 rounded-lg text-xs font-medium text-slate-700 hover:bg-slate-100"
                        >
                          <Pencil className="w-3.5 h-3.5" />
                          Edit
                        </Link>
                      </div>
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
            pageSize={pageSize}
            onPageChange={setPage}
          />
        </div>
      )}
    </div>
  );
}
