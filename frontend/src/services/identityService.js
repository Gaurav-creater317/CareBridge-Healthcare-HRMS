import api from './api';

const identityService = {
  async getUsers({ page = 1, pageSize = 10, search = '', role = '', isActive = '' } = {}) {
    const params = { page, pageSize };
    if (search) params.search = search;
    if (role) params.role = role;
    if (isActive !== '') params.isActive = isActive;
    const { data } = await api.get('/users', { params });
    return data;
  },

  async getRoles() {
    const { data } = await api.get('/users/roles');
    return data;
  },

  async createUser(payload) {
    const { data } = await api.post('/users', payload);
    return data;
  },

  async updateUser(id, payload) {
    const { data } = await api.put(`/users/${id}`, payload);
    return data;
  },

  async updateUserStatus(id, isActive) {
    const { data } = await api.patch(`/users/${id}/status`, { isActive });
    return data;
  },

  async resetUserPassword(id, newPassword) {
    await api.patch(`/users/${id}/password`, { newPassword });
  },

  async getAuditLogs({ page = 1, pageSize = 15, action = '', search = '' } = {}) {
    const params = { page, pageSize };
    if (action) params.action = action;
    if (search) params.search = search;
    const { data } = await api.get('/users/audit-logs', { params });
    return data;
  },

  async getPracticeSettings() {
    const { data } = await api.get('/settings/practice');
    return data;
  },

  async updatePracticeSettings(payload) {
    const { data } = await api.put('/settings/practice', payload);
    return data;
  },
};

export default identityService;
