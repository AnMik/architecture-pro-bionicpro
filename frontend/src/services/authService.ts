import axios, { AxiosInstance } from 'axios';
import { LoginCredentials, AuthResponse } from '../types/auth';
import { hasSessionCookie } from '../utils/cookieParser';

class AuthService {
  private apiClient: AxiosInstance;
  private readonly API_URL: string;

  constructor() {
    this.API_URL = process.env.REACT_APP_API_URL || '';
    
    this.apiClient = axios.create({
      baseURL: this.API_URL,
      withCredentials: true, // Отправляем и получаем cookies
      headers: {
        'Content-Type': 'application/json',
      },
    });
  }

  async login(credentials: LoginCredentials): Promise<string> {
    try {
      const response = await this.apiClient.post<AuthResponse>('/api/auth/login', credentials);
      console.log(response.data.userId);
      return response.data.userId;

    } catch (error) {
      throw this.handleError(error);
    }
  }

  async validateSession(): Promise<string> {
    try {
      const response = await this.apiClient.get<AuthResponse>('/api/auth/validate');
      console.log('validateSession');
      console.log(response);
      return response.data.userId;
      
    } catch (error) {
      throw this.handleError(error);
    }
  }

  async logout(): Promise<void> {
    try {
      await this.apiClient.post('/api/auth/logout');
      // Cookie автоматически удалена
    } catch (error) {
      // Даже если ошибка, очищаем локальное состояние
      throw this.handleError(error);
    }
  }

  isSessionValid(): boolean {
    return hasSessionCookie();
  }

  private handleError(error: any): Error {
    if (axios.isAxiosError(error)) {
      if (error.response?.status === 401) {
        return new Error('Неверные учетные данные или сессия истекла');
      }
      if (error.response?.status === 400) {
        return new Error('Неверный формат запроса');
      }
      return new Error(error.message || 'Ошибка при запросе');
    }
    return new Error('Неизвестная ошибка');
  }
}

export default new AuthService();