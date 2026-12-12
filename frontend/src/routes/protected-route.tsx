import type { ReactNode } from "react";
import { Link, Navigate, Outlet, useLocation } from "react-router-dom";
import { useAuthStore } from "../store/auth-store";

export function ProtectedRoute() {
  const initialized = useAuthStore((state) => state.initialized);
  const user = useAuthStore((state) => state.user);
  const location = useLocation();

  if (!initialized) {
    return (
      <main className="grid min-h-screen place-items-center bg-canvas">
        <div className="flex items-center gap-3 text-sm text-muted-foreground" role="status">
          <span className="loading-orbit" />
          Restoring secure session
        </div>
      </main>
    );
  }

  return user ? <Outlet /> : <Navigate to="/login" replace state={{ from: location.pathname }} />;
}

export function PermissionGate({
  permission,
  children,
}: {
  permission: string;
  children: ReactNode;
}) {
  const user = useAuthStore((state) => state.user);
  if (user?.permissions.includes(permission)) return children;

  return (
    <section className="access-denied" role="status">
      <p className="eyebrow">WORKSPACE ACCESS</p>
      <h1>This view isn’t available to your role.</h1>
      <p>Ask a workspace administrator if you need access to this area.</p>
      <Link to="/settings">Return to settings</Link>
    </section>
  );
}
