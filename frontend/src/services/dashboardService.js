import api from './api';

const dashboardService = {
  async getFrontDeskStats() {
    const { data } = await api.get('/dashboard/frontdesk');
    return data;
  },

  async getHrmsSummary(date = '') {
    const params = date ? { date } : {};
    const { data } = await api.get('/hrms/dashboard/summary', { params });
    return data;
  },

  async getHrmsAiInsights(payload = {}) {
    const { data } = await api.post('/hrms/dashboard/ai-insights', payload);
    return data;
  },
};

export default dashboardService;
