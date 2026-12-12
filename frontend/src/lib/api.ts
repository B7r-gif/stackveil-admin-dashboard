import axios, {
  type AxiosError,
  type InternalAxiosRequestConfig,
} from "axios";
import { useAuthStore } from "../store/auth-store";
import {
  createDemoItem,
  demoSummary,
  getDemoPage,
  markDemoNotificationRead,
  updateDemoStatus,
  updateDemoUserRoles,
  updateDemoUserStatus,
} from "./demo-data";
import type {
  AuthResponse,
  DashboardSummary,
  PageResult,
} from "../types/api";

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? "http://localhost:8080/api").replace(/\/+$/, "");
export const isDemoMode = import.meta.env.VITE_DEMO_MODE === "true";

export const api = axios.create({
  baseURL: apiBaseUrl,
  withCredentials: true,
  headers: { "Content-Type": "application/json" },
});

api.interceptors.request.use((config) => {
  const accessToken = useAuthStore.getState().accessToken;
  if (accessToken) config.headers.Authorization = `Bearer ${accessToken}`;
  return config;
});

let refreshRequest: Promise<AuthResponse> | null = null;

api.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const config = error.config as
      | (InternalAxiosRequestConfig & { _retry?: boolean })
      | undefined;
    const isAuthRequest = config?.url?.includes("/auth/");
    if (error.response?.status !== 401 || !config || config._retry || isAuthRequest) {
      return Promise.reject(error);
    }

    config._retry = true;
    try {
      refreshRequest ??= axios
        .post<AuthResponse>(`${apiBaseUrl}/auth/refresh`, null, { withCredentials: true })
        .then((response) => response.data)
        .finally(() => {
          refreshRequest = null;
        });
      const session = await refreshRequest;
      useAuthStore.getState().setSession(session.user, session.accessToken);
      config.headers.Authorization = `Bearer ${session.accessToken}`;
      return api(config);
    } catch (refreshError) {
      useAuthStore.getState().clearSession();
      return Promise.reject(refreshError);
    }
  },
);

export async function login(email: string, password: string): Promise<AuthResponse> {
  const response = await api.post<AuthResponse>("/auth/login", { email, password });
  return response.data;
}

export async function refreshSession(): Promise<AuthResponse> {
  const response = await api.post<AuthResponse>("/auth/refresh", null);
  return response.data;
}

export async function logout(): Promise<void> {
  if (isDemoMode) return;
  await api.post("/auth/logout", null);
}

export async function getPage<T>(
  path: string,
  page = 1,
  pageSize = 100,
): Promise<PageResult<T>> {
  if (isDemoMode) return getDemoPage<T>(path, page, pageSize);
  const response = await api.get<PageResult<T>>(path, { params: { page, pageSize } });
  return response.data;
}

export async function getSummary(): Promise<DashboardSummary> {
  if (isDemoMode) return demoSummary;
  const response = await api.get<DashboardSummary>("/dashboard/summary");
  return response.data;
}

export async function createRecord<T>(
  path: string,
  payload: Record<string, unknown>,
): Promise<T> {
  if (isDemoMode) return createDemoItem<T & Record<string, unknown>>(path, payload);
  const response = await api.post<T>(path, payload);
  return response.data;
}

export async function updateStatus(
  collectionPath: string,
  id: string,
  status: string,
): Promise<void> {
  if (isDemoMode) {
    updateDemoStatus(collectionPath, id, status);
    return;
  }
  const statusRoutes: Record<string, string> = {
    "/tasks": "tasks",
    "/tickets": "tickets",
    "/invoices": "invoices",
  };
  const resource = statusRoutes[collectionPath];
  if (!resource) throw new Error(`Status updates are not supported for ${collectionPath}.`);
  await api.patch(`/${resource}/${id}/status`, { status });
}

export async function markNotificationRead(id: string): Promise<void> {
  if (isDemoMode) {
    markDemoNotificationRead(id);
    return;
  }
  await api.patch(`/notifications/${id}/read`);
}

export async function updateUserStatus(id: string, isActive: boolean): Promise<void> {
  if (isDemoMode) {
    updateDemoUserStatus(id, isActive);
    return;
  }
  await api.patch(`/users/${id}/status`, { isActive });
}

export async function updateUserRoles(id: string, roleKeys: string[]): Promise<void> {
  if (isDemoMode) {
    updateDemoUserRoles(id, roleKeys);
    return;
  }
  await api.put(`/users/${id}/roles`, { roleKeys });
}

export function apiErrorMessage(error: unknown): string {
  if (axios.isAxiosError<{ detail?: string; title?: string }>(error)) {
    return error.response?.data?.detail ?? error.response?.data?.title ?? error.message;
  }
  return error instanceof Error ? error.message : "Something went wrong.";
}
