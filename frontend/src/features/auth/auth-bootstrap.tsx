import { useEffect, type ReactNode } from "react";
import { isDemoMode, refreshSession } from "../../lib/api";
import { demoUser, useAuthStore } from "../../store/auth-store";

export function AuthBootstrap({ children }: { children: ReactNode }) {
  const setSession = useAuthStore((state) => state.setSession);
  const setInitialized = useAuthStore((state) => state.setInitialized);

  useEffect(() => {
    let active = true;
    if (isDemoMode) {
      setSession(demoUser, "demo-session");
      return () => {
        active = false;
      };
    }

    refreshSession()
      .then((session) => {
        if (active) setSession(session.user, session.accessToken);
      })
      .catch(() => {
        if (active) setInitialized(true);
      });

    return () => {
      active = false;
    };
  }, [setInitialized, setSession]);

  return children;
}
