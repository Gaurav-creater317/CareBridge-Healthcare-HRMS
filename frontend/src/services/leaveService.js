import api from './api';

const leaveService = {
  async getLeaves(params = {}) {
    const cleanParams = Object.fromEntries(
      Object.entries(params).filter(([, value]) => value !== '' && value !== null && value !== undefined)
    );
    const { data } = await api.get('/hrms/leaves', { params: cleanParams });
    return data;
  },

  async getLeaveById(id) {
    const { data } = await api.get(`/hrms/leaves/${id}`);
    return data;
  },

  async createLeave(payload) {
    const { data } = await api.post('/hrms/leaves', payload);
    return data;
  },

  async approveLeave(id, payload = {}) {
    const { data } = await api.put(`/hrms/leaves/${id}/approve`, payload);
    return data;
  },

  async rejectLeave(id, payload) {
    const { data } = await api.put(`/hrms/leaves/${id}/reject`, payload);
    return data;
  },
};

export default leaveService;
