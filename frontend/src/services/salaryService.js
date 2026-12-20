import api from './api';

const salaryService = {
  async getConfiguration() {
    const { data } = await api.get('/hrms/salary-configuration');
    return data;
  },

  async updateConfiguration(payload) {
    const { data } = await api.put('/hrms/salary-configuration', payload);
    return data;
  },

  async getComponents(params = {}) {
    const cleanParams = Object.fromEntries(
      Object.entries(params).filter(([, value]) => value !== '' && value !== null && value !== undefined)
    );
    const { data } = await api.get('/hrms/salary-components', { params: cleanParams });
    return data;
  },

  async getComponentById(id) {
    const { data } = await api.get(`/hrms/salary-components/${id}`);
    return data;
  },

  async createComponent(payload) {
    const { data } = await api.post('/hrms/salary-components', payload);
    return data;
  },

  async updateComponent(id, payload) {
    const { data } = await api.put(`/hrms/salary-components/${id}`, payload);
    return data;
  },

  async updateComponentStatus(id, isActive) {
    const { data } = await api.patch(`/hrms/salary-components/${id}/status`, { isActive });
    return data;
  },

  async getEmployeeSalaries(params = {}) {
    const cleanParams = Object.fromEntries(
      Object.entries(params).filter(([, value]) => value !== '' && value !== null && value !== undefined)
    );
    const { data } = await api.get('/hrms/employee-salaries', { params: cleanParams });
    return data;
  },

  async updateEmployeeSalary(employeeId, monthlyGrossSalary) {
    const { data } = await api.patch(`/hrms/employee-salaries/${employeeId}`, {
      monthlyGrossSalary,
    });
    return data;
  },
};

export default salaryService;
