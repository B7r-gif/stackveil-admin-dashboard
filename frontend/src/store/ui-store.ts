import { create } from "zustand";

interface UiState {
  sidebarOpen: boolean;
  compactMode: boolean;
  setSidebarOpen: (open: boolean) => void;
  toggleCompactMode: () => void;
}

export const useUiStore = create<UiState>((set) => ({
  sidebarOpen: false,
  compactMode: false,
  setSidebarOpen: (sidebarOpen) => set({ sidebarOpen }),
  toggleCompactMode: () => set((state) => ({ compactMode: !state.compactMode })),
}));
