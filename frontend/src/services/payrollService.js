import api from './api';

const payrollService = {
  async getPayrollRuns(params = {}) {
    const cleanParams = Object.fromEntries(
      Object.entries(params).filter(([, value]) => value !== '' && value !== null && value !== undefined)
    );
    const { data } = await api.get('/hrms/payroll', { params: cleanParams });
    return data;
  },

  async getPayrollRunById(id, params = {}) {
    const cleanParams = Object.fromEntries(
      Object.entries(params).filter(([, value]) => value !== '' && value !== null && value !== undefined)
    );
    const { data } = await api.get(`/hrms/payroll/${id}`, { params: cleanParams });
    return data;
  },

  async generatePayroll(payload) {
    const { data } = await api.post('/hrms/payroll/generate', payload);
    return data;
  },

  async recalculatePayroll(id) {
    const { data } = await api.post(`/hrms/payroll/${id}/recalculate`);
    return data;
  },

  async lockPayroll(id) {
    const { data } = await api.put(`/hrms/payroll/${id}/lock`);
    return data;
  },

  async approvePayroll(id) {
    const { data } = await api.put(`/hrms/payroll/${id}/approve`);
    return data;
  },

  async disbursePayroll(id) {
    const { data } = await api.put(`/hrms/payroll/${id}/disburse`);
    return data;
  },

  async searchPayslips(params = {}) {
    const cleanParams = Object.fromEntries(
      Object.entries(params).filter(([, value]) => value !== '' && value !== null && value !== undefined)
    );
    const { data } = await api.get('/hrms/payslips', { params: cleanParams });
    return data;
  },

  async getPayslipById(id) {
    const { data } = await api.get(`/hrms/payslips/${id}`);
    return data;
  },

  async downloadPayslipPdf(id, fallbackFileName = 'payslip.pdf') {
    const response = await api.get(`/hrms/payslips/${id}/download`, {
      responseType: 'blob',
    });

    const disposition = response.headers['content-disposition'];
    let fileName = fallbackFileName;
    if (disposition) {
      const match = disposition.match(/filename="?([^"]+)"?/i);
      if (match && match[1]) {
        fileName = match[1];
      }
    }

    const blob = new Blob([response.data], { type: 'application/pdf' });
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.setAttribute('download', fileName);
    document.body.appendChild(link);
    link.click();
    link.remove();
    window.URL.revokeObjectURL(url);
  },
};

export default payrollService;
