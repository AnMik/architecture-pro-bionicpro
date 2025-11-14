import React, { createContext, useReducer, useCallback, useEffect } from 'react';
import authService from '../services/authService';
import { AuthState, LoginCredentials } from '../types/auth';

interface AuthContextType {
  state: AuthState;
  login: (credentials: LoginCredentials) => Promise<void>;
  logout: () => Promise<void>;
  validateSession: () => void;
}

export const AuthContext = createContext<AuthContextType | undefined>(undefined);

type AuthAction =
  | { type: 'LOGIN_START' }
  | { type: 'LOGIN_SUCCESS'; payload: { userId: string; } }
  | { type: 'LOGIN_ERROR'; payload: string; }
  | { type: 'LOGOUT_SUCCESS' }
  | { type: 'SESSION_VALID'; payload: { userId: string }  }
  | { type: 'SESSION_INVALID' }
  | { type: 'CLEAR_ERROR' };

const initialState: AuthState = {
  isAuthenticated: false,
  loading: false,
  error: null,
  userId: ''
};

const authReducer = (state: AuthState, action: AuthAction): AuthState => {
  switch (action.type) {
    case 'LOGIN_START':
      return { ...state, loading: true, error: null, userId: '' };

    case 'LOGIN_SUCCESS':
      return {
        ...state,
        isAuthenticated: true,
        loading: false,
        error: null,
        userId: action.payload.userId
      };

    case 'LOGIN_ERROR':
      return {
        ...state,
        loading: false,
        error: action.payload,
        isAuthenticated: false,
        userId: ''
      };

    case 'LOGOUT_SUCCESS':
      return {
        ...initialState,
      };

    case 'SESSION_VALID':
      return {
        ...state,
        isAuthenticated: true,
        userId: action.payload.userId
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
    const checkSession = async () => {
      try {
        const result = await authService.validateSession();
        console.log('checkSession');
        dispatch({
          type: 'SESSION_VALID',
          payload: { userId: result },
        });
      } catch (error) {
        dispatch({ type: 'SESSION_INVALID' });
      }
    };

    checkSession();
  }, []);

  const login = useCallback(async (credentials: LoginCredentials) => {
    dispatch({ type: 'LOGIN_START' });
    try {
      const result = await authService.login(credentials);
      console.log('login2');
      dispatch({ type: 'LOGIN_SUCCESS', payload: { userId: result } });
    } catch (error) {
      dispatch({
        type: 'LOGIN_ERROR',
        payload: error instanceof Error ? error.message : 'Ошибка входа',
      });
    }
  }, []);

  const logout = useCallback(async () => {
    try {
      await authService.logout();
      dispatch({ type: 'LOGOUT_SUCCESS' });
    } catch (error) {
      console.error('Ошибка выхода:', error);
      dispatch({ type: 'LOGOUT_SUCCESS' });
    }
  }, []);

  const validateSession = useCallback(async () => {
    try {
      const result = await authService.validateSession();
      console.log('validateSession2');
      dispatch({ type: 'SESSION_VALID', payload: { userId: result } });
    } catch (error) {
      dispatch({ type: 'SESSION_INVALID' });
      throw error;
    }
  }, []);

  const value: AuthContextType = {
    state,
    login,
    logout,
    validateSession
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
};