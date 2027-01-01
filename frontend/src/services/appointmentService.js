import api from './api';

const appointmentService = {
  async getProviders() {
    const { data } = await api.get('/providers');
    return data;
  },

  async getAppointments({ page = 1, pageSize = 20, date = '', status = '', doctorUserId = '', patientId = '', search = '' } = {}) {
    const params = { page, pageSize };
    if (date) params.date = date;
    if (status) params.status = status;
    if (doctorUserId) params.doctorUserId = doctorUserId;
    if (patientId) params.patientId = patientId;
    if (search) params.search = search;
    const { data } = await api.get('/appointments', { params });
    return data;
  },

  async getMyAppointments({ page = 1, pageSize = 20 } = {}) {
    const { data } = await api.get('/appointments/my', { params: { page, pageSize } });
    return data;
  },

  async getSlots(doctorUserId, date) {
    const { data } = await api.get('/appointments/slots', { params: { doctorUserId, date } });
    return data;
  },

  async getSchedules(doctorUserId = '') {
    const params = {};
    if (doctorUserId) params.doctorUserId = doctorUserId;
    const { data } = await api.get('/appointments/schedules', { params });
    return data;
  },

  async upsertSchedule(payload) {
    const { data } = await api.put('/appointments/schedules', payload);
    return data;
  },

  async createAppointment(payload) {
    const { data } = await api.post('/appointments', payload);
    return data;
  },

  async rescheduleAppointment(id, payload) {
    const { data } = await api.put(`/appointments/${id}/reschedule`, payload);
    return data;
  },

  async updateStatus(id, status, cancelledReason = '') {
    const { data } = await api.patch(`/appointments/${id}/status`, { status, cancelledReason });
    return data;
  },

  async getMetrics() {
    const { data } = await api.get('/appointments/metrics');
    return data;
  },
};

export default appointmentService;
