import { create } from "zustand";
import type { AuthUser } from "../types/api";

interface AuthState {
  user: AuthUser | null;
  accessToken: string | null;
  initialized: boolean;
  setSession: (user: AuthUser, accessToken: string) => void;
  clearSession: () => void;
  setInitialized: (initialized: boolean) => void;
}

export const useAuthStore = create<AuthState>((set) => ({
  user: null,
  accessToken: null,
  initialized: false,
  setSession: (user, accessToken) => set({ user, accessToken, initialized: true }),
  clearSession: () => set({ user: null, accessToken: null }),
  setInitialized: (initialized) => set({ initialized }),
}));

export const demoUser: AuthUser = {
  id: "c2d25728-7ac1-4f4a-9d0f-3e59d730b8c2",
  email: "alex.morgan@stackveil.local",
  displayName: "Alex Morgan",
  roles: ["admin"],
  permissions: [
    "dashboard.read",
    "users.read",
    "users.manage",
    "projects.read",
    "projects.manage",
    "clients.read",
    "clients.manage",
    "tasks.read",
    "tasks.manage",
    "tickets.read",
    "tickets.manage",
    "invoices.read",
    "invoices.manage",
    "audit.read",
  ],
};
