import React, { createContext, useReducer, useCallback, useEffect } from 'react';
import authService from '../services/authService';
import { AuthState, LoginCredentials } from '../types/auth';
import { onCookieChange } from '../utils/cookieParser';

interface AuthContextType {
  state: AuthState;
  login: (credentials: LoginCredentials) => Promise<void>;
  logout: () => Promise<void>;
  checkSession: () => void;
}

export const AuthContext = createContext<AuthContextType | undefined>(undefined);

type AuthAction =
  | { type: 'LOGIN_START' }
  | { type: 'LOGIN_SUCCESS' }
  | { type: 'LOGIN_ERROR'; payload: string }
  | { type: 'LOGOUT_SUCCESS' }
  | { type: 'SESSION_VALID' }
  | { type: 'SESSION_INVALID' }
  | { type: 'CLEAR_ERROR' };

const initialState: AuthState = {
  isAuthenticated: false,
  loading: false,
  error: null,
};

const authReducer = (state: AuthState, action: AuthAction): AuthState => {
  switch (action.type) {
    case 'LOGIN_START':
      return { ...state, loading: true, error: null };

    case 'LOGIN_SUCCESS':
      return {
        ...state,
        isAuthenticated: true,
        loading: false,
        error: null,
      };

    case 'LOGIN_ERROR':
      return {
        ...state,
        loading: false,
        error: action.payload,
        isAuthenticated: false,
      };

    case 'LOGOUT_SUCCESS':
      return {
        ...initialState,
      };

    case 'SESSION_VALID':
      return {
        ...state,
        isAuthenticated: true,
      };

    case 'SESSION_INVALID':
      return {
        ...initialState,
      };

    case 'CLEAR_ERROR':
      return {
        ...state,
        error: null,
      };

    default:
      return state;
  }
};

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({
  children,
}) => {
  const [state, dispatch] = useReducer(authReducer, initialState);

  // Проверяем сессию при загрузке приложения
  useEffect(() => {
    const checkSession = () => {
      if (authService.isSessionValid()) {
        dispatch({ type: 'SESSION_VALID' });
      } else {
        dispatch({ type: 'SESSION_INVALID' });
      }
    };

    checkSession();

    // Отслеживаем изменения cookies
    const unsubscribe = onCookieChange(() => {
      checkSession();
    });

    return () => unsubscribe();
  }, []);

  const login = useCallback(async (credentials: LoginCredentials) => {
    dispatch({ type: 'LOGIN_START' });
    try {
      await authService.login(credentials);
      dispatch({ type: 'LOGIN_SUCCESS' });
    } catch (error) {
      dispatch({
        type: 'LOGIN_ERROR',
        payload: error instanceof Error ? error.message : 'Ошибка входа',
      });
      throw error;
    }
  }, []);

  const logout = useCallback(async () => {
    try {
      await authService.logout();
    } catch (error) {
      console.error('Ошибка выхода:', error);
    }
    dispatch({ type: 'LOGOUT_SUCCESS' });
  }, []);

  const checkSession = useCallback(() => {
    if (authService.isSessionValid()) {
      dispatch({ type: 'SESSION_VALID' });
    } else {
      dispatch({ type: 'SESSION_INVALID' });
    }
  }, []);

  const value: AuthContextType = {
    state,
    login,
    logout,
    checkSession,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
};