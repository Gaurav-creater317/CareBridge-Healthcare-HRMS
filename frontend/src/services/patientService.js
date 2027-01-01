import api from './api';

const patientService = {
  async createPatient(payload) {
    const { data } = await api.post('/patients', payload);
    return data;
  },

  async getPatients({ page = 1, pageSize = 10, search = '', status = '', sortBy = 'createdAt', sortDir = 'desc' } = {}) {
    const params = { page, pageSize, search, sortBy, sortDir };
    if (status) params.status = status;
    const { data } = await api.get('/patients', { params });
    return data;
  },

  async searchPatients(query) {
    const { data } = await api.get('/patients/search', {
      params: { query },
    });
    return data;
  },

  async getPatientById(id) {
    const { data } = await api.get(`/patients/${id}`);
    return data;
  },

  async getPatientSummary(id) {
    const { data } = await api.get(`/patients/${id}/summary`);
    return data;
  },

  async updatePatient(id, payload) {
    const { data } = await api.put(`/patients/${id}`, payload);
    return data;
  },

  async updatePatientStatus(id, status) {
    const { data } = await api.patch(`/patients/${id}/status`, { status });
    return data;
  },

  async linkUser(id, userId) {
    const { data } = await api.patch(`/patients/${id}/link-user`, { userId });
    return data;
  },

  async getMyProfile() {
    const { data } = await api.get('/patients/me');
    return data;
  },

  async updateMyProfile(payload) {
    const { data } = await api.put('/patients/me', payload);
    return data;
  },

  async getMetrics() {
    const { data } = await api.get('/patients/metrics');
    return data;
  },

  async extractFromDocument(file) {
    const formData = new FormData();
    formData.append('file', file);
    const { data } = await api.post('/ai-registration/extract', formData, {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    });
    return data;
  },
};

export default patientService;
