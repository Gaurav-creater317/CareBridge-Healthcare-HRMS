import api from './api';

const billingService = {
  async getClaims({ page = 1, pageSize = 20, patientId = '', status = '', search = '' } = {}) {
    const params = { page, pageSize };
    if (patientId) params.patientId = patientId;
    if (status) params.status = status;
    if (search) params.search = search;
    const { data } = await api.get('/claims', { params });
    return data;
  },

  async getClaimById(id) {
    const { data } = await api.get(`/claims/${id}`);
    return data;
  },

  async createClaim(payload) {
    const { data } = await api.post('/claims', payload);
    return data;
  },

  async recordPayment(claimId, payload) {
    const { data } = await api.post(`/claims/${claimId}/payments`, payload);
    return data;
  },

  async denyClaim(claimId, denialReason) {
    const { data } = await api.put(`/claims/${claimId}/deny`, { denialReason });
    return data;
  },

  async getSummary() {
    const { data } = await api.get('/billing/summary');
    return data;
  },

  async getMyStatements({ page = 1, pageSize = 20 } = {}) {
    const { data } = await api.get('/billing/my-statements', { params: { page, pageSize } });
    return data;
  },
};

export default billingService;
