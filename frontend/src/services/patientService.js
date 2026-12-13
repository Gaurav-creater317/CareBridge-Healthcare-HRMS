import api from './api';

const patientService = {
  async createPatient(payload) {
    const { data } = await api.post('/patients', payload);
    return data;
  },

  async getPatients({ page = 1, pageSize = 10, search = '', sortBy = 'createdAt', sortDir = 'desc' } = {}) {
    const { data } = await api.get('/patients', {
      params: { page, pageSize, search, sortBy, sortDir },
    });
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

  async updatePatient(id, payload) {
    const { data } = await api.put(`/patients/${id}`, payload);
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
