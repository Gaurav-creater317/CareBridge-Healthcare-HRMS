import api from './api';

const preAuthorizationService = {
  async createPreAuthorization(formValues, files = []) {
    const formData = new FormData();
    formData.append('patientId', String(formValues.patientId));
    formData.append('insuranceProvider', formValues.insuranceProvider);
    formData.append('insurancePolicyNumber', formValues.insurancePolicyNumber);
    formData.append('policyHolderName', formValues.policyHolderName);
    formData.append('requestedProcedure', formValues.requestedProcedure);
    formData.append('reasonForRequest', formValues.reasonForRequest);
    formData.append('estimatedCost', String(formValues.estimatedCost));
    formData.append('requestDate', formValues.requestDate);
    if (formValues.additionalNotes) {
      formData.append('additionalNotes', formValues.additionalNotes);
    }

    if (files && files.length > 0) {
      Array.from(files).forEach((file) => {
        formData.append('supportingDocuments', file);
      });
    }

    const { data } = await api.post('/preauthorizations', formData, {
      headers: {
        'Content-Type': 'multipart/form-data',
      },
    });
    return data;
  },

  async getPreAuthorizations({ page = 1, pageSize = 10, search = '', patientId = null } = {}) {
    const params = { page, pageSize, search };
    if (patientId) {
      params.patientId = patientId;
    }
    const { data } = await api.get('/preauthorizations', { params });
    return data;
  },

  async getPreAuthorizationById(id) {
    const { data } = await api.get(`/preauthorizations/${id}`);
    return data;
  },

  async approvePreAuthorization(id, notes = '') {
    const { data } = await api.put(`/preauthorizations/${id}/approve`, { notes });
    return data;
  },

  async denyPreAuthorization(id, notes = '') {
    const { data } = await api.put(`/preauthorizations/${id}/deny`, { notes });
    return data;
  },

  async downloadDocument(preAuthId, docId, fileName) {
    const response = await api.get(`/preauthorizations/${preAuthId}/documents/${docId}`, {
      responseType: 'blob',
    });
    const url = window.URL.createObjectURL(new Blob([response.data]));
    const link = document.createElement('a');
    link.href = url;
    link.setAttribute('download', fileName);
    document.body.appendChild(link);
    link.click();
    link.remove();
    window.URL.revokeObjectURL(url);
  },
};

export default preAuthorizationService;
