export interface AuthState {
  isAuthenticated: boolean;
  loading: boolean;
  error: string | null;
  userId: string;
}

export interface LoginCredentials {
  username: string;
  password: string;
}

export interface AuthResponse {
  userId: string;
}

export interface PdfReportResponse {
  reportUrl: string;
  reportName: string;
  isFromCache: boolean;
}

export interface ReportResponse {
  userId: string;
  name: string;
  phone: string;
  email: string;
  prosthesisType: string;
  muscleGroup: string;
  signalFrequency: string;
  signalDuration: string;
  signalAmplitude: string;
  signalTime: string;
  createdAt: string;
}
