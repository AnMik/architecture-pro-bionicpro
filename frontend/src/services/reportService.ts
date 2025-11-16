import axios, { AxiosInstance } from 'axios';
import { ReportResponse, PdfReportResponse } from '../types/auth';

class ReportService {
  private apiClient: AxiosInstance;
  private readonly API_URL: string;

  constructor() {
    this.API_URL = process.env.REACT_APP_REPORT_API_URL || '';
    this.apiClient = axios.create({ baseURL: this.API_URL });
  }

  async get(userId: string): Promise<ReportResponse[]> {
    const response = await this.apiClient.get<ReportResponse[]>(`/api/report/${userId}`);
    return response.data;
  }

  async getPdf(userId: string): Promise<PdfReportResponse> {
    const response = await this.apiClient.get<PdfReportResponse>(`/api/report/${userId}`);
    return response.data;
  }
}

export default new ReportService();