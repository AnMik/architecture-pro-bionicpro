import { useState, useCallback } from 'react';
import axios, { AxiosInstance } from 'axios';

// Создаем общий axios инстанс для API запросов
const apiClient: AxiosInstance = axios.create({
  baseURL: process.env.REACT_APP_API_URL || 'https://localhost:8081',
  withCredentials: true, // Отправляем cookies
});

// Interceptor для обработки 401 ошибок
apiClient.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401) {
      // Сессия истекла, редиректим на логин
      window.location.href = '/login';
    }
    return Promise.reject(error);
  }
);

interface UseApiState<T> {
  data: T | null;
  loading: boolean;
  error: string | null;
}

export const useApi = <T,>() => {
  const [state, setState] = useState<UseApiState<T>>({
    data: null,
    loading: false,
    error: null,
  });

  const request = useCallback(
    async (
      method: 'get' | 'post' | 'put' | 'delete' | 'patch',
      url: string,
      data?: any
    ) => {
      setState({ data: null, loading: true, error: null });

      try {
        const response = await apiClient[method]<T>(url, data);
        setState({ data: response.data, loading: false, error: null });
        return response.data;
      } catch (error) {
        const errorMessage =
          error instanceof Error ? error.message : 'Ошибка запроса';
        setState({ data: null, loading: false, error: errorMessage });
        throw error;
      }
    },
    []
  );

  return {
    ...state,
    get: (url: string) => request('get', url),
    post: (url: string, data: any) => request('post', url, data),
    put: (url: string, data: any) => request('put', url, data),
    delete: (url: string) => request('delete', url),
    patch: (url: string, data: any) => request('patch', url, data),
  };
};