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

  async getMlAbsenteeismOverview(department = '') {
    const params = department ? { department } : {};
    const { data } = await api.get('/hrms/ml/overview', { params });
    return data;
  },

  async predictEmployeeAbsenteeism(payload) {
    const { data } = await api.post('/hrms/ml/predict', payload);
    return data;
  },

  async getStaffingInsights() {
    const { data } = await api.get('/staffing-insights');
    return data;
  },
};

export default dashboardService;
