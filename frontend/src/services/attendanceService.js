import api from './api';

const attendanceService = {
  async getDailyOverview({ date, search = '', departmentId = '', status = '' } = {}) {
    const params = {};
    if (date) params.date = date;
    if (search) params.search = search;
    if (departmentId) params.departmentId = departmentId;
    if (status) params.status = status;

    const { data } = await api.get('/hrms/attendance', { params });
    return data;
  },

  async getByDateRange({ fromDate, toDate, departmentId = '', status = '', search = '' } = {}) {
    const params = { fromDate, toDate };
    if (departmentId) params.departmentId = departmentId;
    if (status) params.status = status;
    if (search) params.search = search;

    const { data } = await api.get('/hrms/attendance/range', { params });
    return data;
  },

  async getByEmployee(employeeId, { fromDate = '', toDate = '' } = {}) {
    const params = {};
    if (fromDate) params.fromDate = fromDate;
    if (toDate) params.toDate = toDate;

    const { data } = await api.get(`/hrms/attendance/employee/${employeeId}`, { params });
    return data;
  },

  async getMonthlySummary({ employeeId, year, month }) {
    const { data } = await api.get('/hrms/attendance/monthly-summary', {
      params: { employeeId, year, month },
    });
    return data;
  },

  async markAttendance(payload) {
    const { data } = await api.post('/hrms/attendance', payload);
    return data;
  },

  async checkIn(payload) {
    const { data } = await api.post('/hrms/attendance/check-in', payload);
    return data;
  },

  async checkOut(payload) {
    const { data } = await api.post('/hrms/attendance/check-out', payload);
    return data;
  },

  async updateAttendance(id, payload) {
    const { data } = await api.put(`/hrms/attendance/${id}`, payload);
    return data;
  },

  async importCsv(file) {
    const formData = new FormData();
    formData.append('file', file);
    const { data } = await api.post('/hrms/attendance/import', formData, {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    });
    return data;
  },

  async exportCsv({ date, search = '', departmentId = '', status = '' } = {}) {
    const params = {};
    if (date) params.date = date;
    if (search) params.search = search;
    if (departmentId) params.departmentId = departmentId;
    if (status) params.status = status;

    const response = await api.get('/hrms/attendance/export', {
      params,
      responseType: 'blob',
    });

    const url = window.URL.createObjectURL(new Blob([response.data], { type: 'text/csv;charset=utf-8;' }));
    const link = document.createElement('a');
    link.href = url;
    link.setAttribute('download', `attendance-${date || 'export'}.csv`);
    document.body.appendChild(link);
    link.click();
    link.remove();
    window.URL.revokeObjectURL(url);
  },
};

export default attendanceService;
