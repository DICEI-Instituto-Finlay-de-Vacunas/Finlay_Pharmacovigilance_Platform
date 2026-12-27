import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from 'react';
import { askForSession, finishSignOut, onSessionEnd, rememberedUser, signIn, signOut, type User } from '../services/session';
import { getAccessToken } from '../services/token-manager';
import { clearStaffData } from '../offline/device-data';
import { flush } from '../offline/outbox';

export type { User };

interface AuthContextType {
  user: User | null;
  isAuthenticated: boolean;
  /** Only while it is not known whether somebody is signed in; public pages never wait for it. */
  isLoading: boolean;
  /** Working with what is on this device: the server has not confirmed the session. */
  isOffline: boolean;
  login: (email: string, password: string, token?: string | null) => Promise<User>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthContextType | null>(null);

export const AuthProvider = ({ children }: { children: ReactNode }) => {
  // Whoever was working here keeps working, with or without a connection.
  const [user, setUser] = useState<User | null>(rememberedUser);
  const [isOffline, setOffline] = useState(false);

  const confirm = useCallback(async () => {
    if (!rememberedUser()) return finishSignOut();
    try {
      setUser(await askForSession());
      setOffline(false);
      void flush(true);
    } catch {
      setOffline(true);
    }
  }, []);

  useEffect(() => {
    onSessionEnd(() => setUser(null));
    void confirm();
    const again = () => { if (!getAccessToken()) void confirm(); };
    window.addEventListener('online', again);
    const timer = setInterval(again, 60_000); // "online" is not reliable in every phone
    return () => { window.removeEventListener('online', again); clearInterval(timer); };
  }, [confirm]);

  const login = async (email: string, password: string, token?: string | null) => {
    const signedIn = await signIn(email, password, token);
    setUser(signedIn);
    setOffline(false);
    void flush(true);
    return signedIn;
  };

  const logout = async () => {
    if (user) await clearStaffData(user.id);
    setUser(null);
    await signOut();
  };

  return (
    <AuthContext.Provider value={{ user, isAuthenticated: !!user, isLoading: false, isOffline, login, logout }}>{children}</AuthContext.Provider>
  );
};

export const useAuth = () => {
  const context = useContext(AuthContext);
  if (!context) throw new Error('useAuth debe usarse dentro de AuthProvider');
  return context;
};
