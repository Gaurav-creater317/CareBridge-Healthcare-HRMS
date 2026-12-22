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
};

export default dashboardService;
