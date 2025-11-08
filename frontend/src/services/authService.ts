import axios, { AxiosInstance } from 'axios';
import { LoginCredentials } from '../types/auth';
import { hasSessionCookie } from '../utils/cookieParser';

class AuthService {
  private apiClient: AxiosInstance;
  private readonly API_URL: string;

  constructor() {
    this.API_URL = process.env.REACT_APP_API_URL || 'https://localhost:8081';
    
    this.apiClient = axios.create({
      baseURL: this.API_URL,
      withCredentials: true, // Отправляем и получаем cookies
      headers: {
        'Content-Type': 'application/json',
      },
    });
  }

  /**
   * Вход в систему
   * API не возвращает тело ответа, но устанавливает HTTP-only cookie
   */
  async login(credentials: LoginCredentials): Promise<void> {
    try {
      await this.apiClient.post('/api/auth/login', credentials);
      
      console.log("post success");

      // После успешного запроса session cookie установлена автоматически
      //if (!hasSessionCookie()) {
        //throw new Error('Session cookie не установлена');
      //}
    } catch (error) {
      throw this.handleError(error);
    }
  }

  /**
   * Выход из системы
   * API не возвращает тело ответа, но удаляет HTTP-only cookie
   */
  async logout(): Promise<void> {
    try {
      await this.apiClient.post('/api/auth/logout');
      // Cookie автоматически удалена
    } catch (error) {
      // Даже если ошибка, очищаем локальное состояние
      throw this.handleError(error);
    }
  }

  /**
   * Проверить наличие активной сессии
   * Проверяем наличие session cookie
   */
  isSessionValid(): boolean {
    return hasSessionCookie();
  }

  /**
   * Обработка ошибок
   */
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