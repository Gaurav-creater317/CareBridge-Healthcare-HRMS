import api from './api';

const dashboardService = {
  async getFrontDeskStats() {
    const { data } = await api.get('/dashboard/frontdesk');
    return data;
  },
};

export default dashboardService;
