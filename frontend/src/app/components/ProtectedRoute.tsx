import type { ReactElement } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import { useAuth, type User } from '@/app/context/AuthContext';

export default function ProtectedRoute({ children, roles }: { children: ReactElement; roles: User['role'][] }) {
  const { user } = useAuth();
  const location = useLocation();
  if (!user) return <Navigate to="/login" replace state={{ from: location.pathname + location.search, roles }} />;
  return roles.includes(user.role) ? children : <Navigate to="/" replace />;
}
