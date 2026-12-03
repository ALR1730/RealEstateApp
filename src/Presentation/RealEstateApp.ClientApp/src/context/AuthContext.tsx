import React, { createContext, useContext, useState, useEffect, useCallback } from 'react';
import { User, AuthResponse } from '../types';
import { authService } from '../api/services';
import { clearAccessToken, setAccessToken } from '../api/tokenStore';

interface AuthContextType {
  user: User | null;
  token: string | null;
  isAuthenticated: boolean;
  isLoading: boolean;
  login: (email: string, pass: string) => Promise<AuthResponse>;
  logout: () => void;
  hasRole: (role: string) => boolean;
  isAdmin: boolean;
  isAgent: boolean;
  isClient: boolean;
  isDeveloper: boolean;
  isOwner: boolean;
  refreshProfile: () => Promise<void>;
}

const AuthContext = createContext<AuthContextType | undefined>(undefined);

function removeLegacyAuthStorage(): void {
  try {
    localStorage.removeItem('realestate_jwt_token');
    localStorage.removeItem('realestate_user');
  } catch {
    // Ignore storage access errors
  }
}

function mapAuthResponseToUser(response: AuthResponse): User {
  return {
    id: response.id,
    userName: response.userName,
    email: response.email,
    roles: response.roles || [],
    isVerified: response.isVerified,
    jwToken: response.jwToken,
  };
}

export const AuthProvider: React.FC<{ children: React.ReactNode }> = ({ children }) => {
  const [user, setUser] = useState<User | null>(null);
  const [token, setToken] = useState<string | null>(null);
  const [isLoading, setIsLoading] = useState<boolean>(true);

  const clearSessionState = useCallback(() => {
    clearAccessToken();
    setToken(null);
    setUser(null);
    removeLegacyAuthStorage();
  }, []);

  const logout = useCallback(() => {
    clearSessionState();
    authService.revokeSession().catch(() => undefined);
  }, [clearSessionState]);

  useEffect(() => {
    const handleLogout = () => clearSessionState();
    const handleTokenRefreshed = (event: Event) => {
      const detail = (event as CustomEvent<AuthResponse>).detail;
      if (detail && !detail.hasError && detail.jwToken) {
        setAccessToken(detail.jwToken);
        setToken(detail.jwToken);
        setUser((current) => ({
          ...mapAuthResponseToUser(detail),
          firstName: current?.firstName,
          lastName: current?.lastName,
          phone: current?.phone,
          photoUrl: current?.photoUrl,
        }));
      }
    };

    window.addEventListener('auth:logout', handleLogout);
    window.addEventListener('auth:token-refreshed', handleTokenRefreshed);
    return () => {
      window.removeEventListener('auth:logout', handleLogout);
      window.removeEventListener('auth:token-refreshed', handleTokenRefreshed);
    };
  }, [clearSessionState]);

  useEffect(() => {
    let active = true;
    removeLegacyAuthStorage();

    const restoreSession = async () => {
      try {
        const refreshed = await authService.refreshSession();
        if (!active) return;

        if (!refreshed || refreshed.hasError || !refreshed.jwToken) {
          clearSessionState();
          return;
        }

        setAccessToken(refreshed.jwToken);
        setToken(refreshed.jwToken);
        setUser(mapAuthResponseToUser(refreshed));

        try {
          const profile = await authService.getProfile();
          if (!active || !profile) return;
          setUser((current) => {
            if (!current) return current;
            return {
              ...current,
              firstName: profile.firstName,
              lastName: profile.lastName,
              phone: profile.phone,
              photoUrl: profile.profilePictureUrl,
            };
          });
        } catch {
          // Profile enrichment is best-effort
        }
      } catch {
        if (!active) return;
        clearSessionState();
      } finally {
        if (active) setIsLoading(false);
      }
    };

    restoreSession();
    return () => {
      active = false;
    };
  }, [clearSessionState]);

  const login = async (email: string, pass: string): Promise<AuthResponse> => {
    const response = await authService.login(email, pass);
    if (!response.hasError && response.jwToken) {
      setAccessToken(response.jwToken);
      setToken(response.jwToken);
      setUser(mapAuthResponseToUser(response));
    }
    return response;
  };

  const refreshProfile = async () => {
    try {
      const profile = await authService.getProfile();
      if (profile) {
        setUser((current) => {
          if (!current) return current;
          return {
            ...current,
            firstName: profile.firstName,
            lastName: profile.lastName,
            phone: profile.phone,
            photoUrl: profile.profilePictureUrl,
          };
        });
      }
    } catch {
      // Ignore profile refresh errors
    }
  };

  const hasRole = (role: string): boolean => {
    if (!user || !user.roles) return false;
    return user.roles.some((r) => r.toLowerCase() === role.toLowerCase());
  };

  const isAdmin = hasRole('Admin');
  const isAgent = hasRole('Agent');
  const isClient = hasRole('Client');
  const isDeveloper = hasRole('Developer');
  const isOwner = hasRole('Owner');

  return (
    <AuthContext.Provider
      value={{
        user,
        token,
        isAuthenticated: !!user && !!token,
        isLoading,
        login,
        logout,
        hasRole,
        isAdmin,
        isAgent,
        isClient,
        isDeveloper,
        isOwner,
        refreshProfile,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};

export const useAuth = (): AuthContextType => {
  const context = useContext(AuthContext);
  if (!context) {
    throw new Error('useAuth debe ser utilizado dentro de un AuthProvider');
  }
  return context;
};
