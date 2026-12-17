import api from './api';

const employeeService = {
  async getEmployees({
    page = 1,
    pageSize = 10,
    search = '',
    departmentId = '',
    status = '',
  } = {}) {
    const params = { page, pageSize };
    if (search) params.search = search;
    if (departmentId) params.departmentId = departmentId;
    if (status) params.status = status;

    const { data } = await api.get('/employees', { params });
    return data;
  },

  async getEmployeeById(id) {
    const { data } = await api.get(`/employees/${id}`);
    return data;
  },

  async createEmployee(payload) {
    const { data } = await api.post('/employees', payload);
    return data;
  },

  async updateEmployee(id, payload) {
    const { data } = await api.put(`/employees/${id}`, payload);
    return data;
  },

  async updateEmployeeStatus(id, employmentStatus) {
    const { data } = await api.patch(`/employees/${id}/status`, { employmentStatus });
    return data;
  },

  async getDepartments() {
    const { data } = await api.get('/employees/departments');
    return data;
  },
};

export default employeeService;
