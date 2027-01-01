import api from './api';

const clinicalService = {
  async getEncounters({ page = 1, pageSize = 20, status = '', patientId = '', search = '' } = {}) {
    const params = { page, pageSize };
    if (status) params.status = status;
    if (patientId) params.patientId = patientId;
    if (search) params.search = search;
    const { data } = await api.get('/encounters', { params });
    return data;
  },

  async getEncounterById(id) {
    const { data } = await api.get(`/encounters/${id}`);
    return data;
  },

  async createEncounter(payload) {
    const { data } = await api.post('/encounters', payload);
    return data;
  },

  async updateEncounterStatus(id, status) {
    const { data } = await api.patch(`/encounters/${id}/status`, { status });
    return data;
  },

  async getEncounterMetrics() {
    const { data } = await api.get('/encounters/metrics');
    return data;
  },

  async getVitalsByEncounter(encounterId) {
    const { data } = await api.get(`/vitals/encounter/${encounterId}`);
    return data;
  },

  async recordVital(payload) {
    const { data } = await api.post('/vitals', payload);
    return data;
  },

  async getSoapNotes({ page = 1, pageSize = 20, status = '', search = '' } = {}) {
    const params = { page, pageSize };
    if (status) params.status = status;
    if (search) params.search = search;
    const { data } = await api.get('/soap-notes', { params });
    return data;
  },

  async getSoapByEncounter(encounterId) {
    const { data } = await api.get(`/soap-notes/encounter/${encounterId}`);
    return data;
  },

  async getSoapById(id) {
    const { data } = await api.get(`/soap-notes/${id}`);
    return data;
  },

  async saveSoapDraft(payload) {
    const { data } = await api.post('/soap-notes/draft', payload);
    return data;
  },

  async signSoapNote(id) {
    const { data } = await api.post(`/soap-notes/${id}/sign`);
    return data;
  },

  async addSoapAmendment(id, payload) {
    const { data } = await api.post(`/soap-notes/${id}/amendments`, payload);
    return data;
  },

  async getMySignedSummaries() {
    const { data } = await api.get('/soap-notes/my-summaries');
    return data;
  },

  async getPrescriptions({ page = 1, pageSize = 20, patientId = '', status = '', search = '' } = {}) {
    const params = { page, pageSize };
    if (patientId) params.patientId = patientId;
    if (status) params.status = status;
    if (search) params.search = search;
    const { data } = await api.get('/prescriptions', { params });
    return data;
  },

  async getMyPrescriptions({ page = 1, pageSize = 20 } = {}) {
    const { data } = await api.get('/prescriptions/my', { params: { page, pageSize } });
    return data;
  },

  async createPrescription(payload) {
    const { data } = await api.post('/prescriptions', payload);
    return data;
  },

  async updatePrescriptionStatus(id, status) {
    const { data } = await api.patch(`/prescriptions/${id}/status`, { status });
    return data;
  },
};

export default clinicalService;
