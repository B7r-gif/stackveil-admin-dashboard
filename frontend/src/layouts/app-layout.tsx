import { useQuery, useQueryClient } from "@tanstack/react-query";
import {
  Activity,
  Bell,
  BriefcaseBusiness,
  CalendarDays,
  Check,
  ChevronDown,
  CircleHelp,
  Command,
  FileText,
  FolderKanban,
  LayoutDashboard,
  LogOut,
  Menu,
  Search,
  Settings2,
  Shield,
  Ticket,
  Users,
  X,
} from "lucide-react";
import { useMemo, useState } from "react";
import { NavLink, Outlet, useLocation, useNavigate } from "react-router-dom";
import { toast } from "sonner";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "../components/ui/dialog";
import { getPage, isDemoMode, logout } from "../lib/api";
import { initials } from "../lib/format";
import type { NotificationItem } from "../types/api";
import { useAuthStore } from "../store/auth-store";
import { useUiStore } from "../store/ui-store";
import { BrandMark } from "../features/auth/auth-pages";

type NavigationItem = {
  title: string;
  to: string;
  icon: typeof LayoutDashboard;
  permission?: string;
};

const navigation: { label: string; items: NavigationItem[] }[] = [
  {
    label: "WORKSPACE",
    items: [
      { title: "Overview", to: "/", icon: LayoutDashboard, permission: "dashboard.read" },
      { title: "Projects", to: "/projects", icon: FolderKanban, permission: "projects.read" },
      { title: "Clients", to: "/clients", icon: BriefcaseBusiness, permission: "clients.read" },
      { title: "Team", to: "/team", icon: Users, permission: "users.read" },
    ],
  },
  {
    label: "DELIVERY",
    items: [
      { title: "Tasks", to: "/tasks", icon: Check, permission: "tasks.read" },
      { title: "Sprints", to: "/sprints", icon: CalendarDays, permission: "tasks.read" },
      { title: "Tickets", to: "/tickets", icon: Ticket, permission: "tickets.read" },
      { title: "Invoices", to: "/invoices", icon: FileText, permission: "invoices.read" },
      { title: "Reports", to: "/reports", icon: Activity, permission: "dashboard.read" },
    ],
  },
  {
    label: "PREFERENCES",
    items: [
      { title: "Notifications", to: "/notifications", icon: Bell },
      { title: "Audit log", to: "/audit-log", icon: Shield, permission: "audit.read" },
      { title: "Settings", to: "/settings", icon: Settings2 },
    ],
  },
];

const routeTitles: Record<string, { title: string; subtitle: string }> = {
  "/": { title: "Overview", subtitle: "Your workspace, in focus." },
  "/projects": { title: "Projects", subtitle: "The work in motion." },
  "/clients": { title: "Clients", subtitle: "People you build with." },
  "/team": { title: "Team", subtitle: "The people behind the work." },
  "/tasks": { title: "Tasks", subtitle: "Small steps, visible progress." },
  "/sprints": { title: "Sprints", subtitle: "Plan the next stretch of work." },
  "/tickets": { title: "Tickets", subtitle: "Keep every issue moving." },
  "/invoices": { title: "Invoices", subtitle: "A clear view of the numbers." },
  "/reports": { title: "Reports", subtitle: "Signals from across your workspace." },
  "/notifications": { title: "Notifications", subtitle: "A short list of what needs you." },
  "/audit-log": { title: "Audit log", subtitle: "A considered record of workspace activity." },
  "/settings": { title: "Settings", subtitle: "Your workspace preferences." },
};

export function AppLayout() {
  const location = useLocation();
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const user = useAuthStore((state) => state.user);
  const clearSession = useAuthStore((state) => state.clearSession);
  const sidebarOpen = useUiStore((state) => state.sidebarOpen);
  const setSidebarOpen = useUiStore((state) => state.setSidebarOpen);
  const [commandOpen, setCommandOpen] = useState(false);
  const [query, setQuery] = useState("");
  const pageInfo = routeTitles[location.pathname] ?? routeTitles["/"];
  const initialsLabel = initials(user?.displayName ?? "SV");
  const { data: noticePage } = useQuery({
    queryKey: ["notifications", "header"],
    queryFn: () => getPage<NotificationItem>("/notifications", 1, 100),
  });
  const unreadCount = noticePage?.items.filter((notice) => !notice.readAt).length ?? 0;
  const permittedNavigation = navigation
    .map((group) => ({
      ...group,
      items: group.items.filter((item) => !item.permission || user?.permissions.includes(item.permission)),
    }))
    .filter((group) => group.items.length > 0);
  const commandItems = permittedNavigation.flatMap((group) => group.items);
  const filteredItems = useMemo(
    () => commandItems.filter((item) => item.title.toLowerCase().includes(query.toLowerCase())),
    [commandItems, query],
  );

  const handleLogout = async () => {
    try {
      await logout();
    } catch {
      toast.error("The server could not confirm sign out. This device session was cleared.");
    } finally {
      clearSession();
      queryClient.clear();
      navigate("/login", { replace: true });
    }
  };

  return (
    <div className={`app-shell ${sidebarOpen ? "sidebar-open" : ""}`}>
      <button
        className={`sidebar-scrim ${sidebarOpen ? "visible" : ""}`}
        aria-label="Close navigation"
        onClick={() => setSidebarOpen(false)}
      />
      <aside className="sidebar">
        <div className="sidebar-brand">
          <NavLink to="/" className="brand-lockup" aria-label="StackVeil overview">
            <BrandMark />
            <span>stackveil</span>
          </NavLink>
          <button
            className="mobile-sidebar-close"
            aria-label="Close navigation"
            onClick={() => setSidebarOpen(false)}
          >
            <X size={18} />
          </button>
        </div>

        <div className="workspace-switcher">
          <div className="workspace-avatar">S</div>
          <div className="workspace-switcher-text">
            <span className="workspace-label">WORKSPACE</span>
            <strong>StackVeil Studio</strong>
          </div>
          <ChevronDown size={15} className="text-muted-foreground" />
        </div>

        <nav className="sidebar-nav" aria-label="Main navigation">
          {permittedNavigation.map((group) => (
            <div className="nav-group" key={group.label}>
              <p className="nav-group-label">{group.label}</p>
              {group.items.map(({ title, to, icon: Icon }) => (
                <NavLink
                  key={to}
                  to={to}
                  end={to === "/"}
                  onClick={() => setSidebarOpen(false)}
                  className={({ isActive }) => `nav-link ${isActive ? "active" : ""}`}
                >
                  <Icon size={17} strokeWidth={1.7} />
                  <span>{title}</span>
                  {title === "Notifications" && unreadCount > 0 && (
                    <span className="nav-count">{unreadCount}</span>
                  )}
                  {title === "Tickets" && <span className="nav-pulse" />}
                </NavLink>
              ))}
            </div>
          ))}
        </nav>

        <div className="sidebar-bottom">
          <div className="system-card">
            <span className="system-beacon" />
            <div>
              <strong>All systems steady</strong>
              <span>Last checked just now</span>
            </div>
            <CircleHelp size={15} className="system-help" />
          </div>
          <div className="profile-strip">
            <div className="avatar avatar-small">{initialsLabel}</div>
            <div className="profile-info">
              <strong>{user?.displayName ?? "Workspace user"}</strong>
              <span>{user?.roles[0] ?? "Member"}</span>
            </div>
            <button className="profile-logout" aria-label="Sign out" onClick={handleLogout}>
              <LogOut size={15} />
            </button>
          </div>
        </div>
      </aside>

      <div className="workspace-frame">
        <header className="topbar">
          <div className="topbar-left">
            <button className="mobile-menu-button" aria-label="Open navigation" onClick={() => setSidebarOpen(true)}>
              <Menu size={19} />
            </button>
            <div className="breadcrumbs">
              <span>WORKSPACE</span>
              <span className="breadcrumb-separator">/</span>
              <strong>{pageInfo.title.toUpperCase()}</strong>
            </div>
          </div>
          <div className="topbar-actions">
            {isDemoMode && <span className="demo-pill"><span /> PREVIEW DATA</span>}
            <button
              className="command-button"
              onClick={() => setCommandOpen(true)}
              aria-label="Search workspace"
            >
              <Search size={15} />
              <span>Search anything</span>
              <kbd><Command size={11} /> K</kbd>
            </button>
            <NavLink className="topbar-icon-button" to="/notifications" aria-label={`Notifications${unreadCount ? `, ${unreadCount} unread` : ""}`}>
              <Bell size={17} />
              {unreadCount > 0 && <span className="notification-dot" />}
            </NavLink>
            <div className="topbar-divider" />
            <div className="topbar-user">
              <div className="avatar avatar-top">{initialsLabel}</div>
              <div>
                <strong>{user?.displayName ?? "Workspace user"}</strong>
                <span>{user?.roles[0]?.toUpperCase() ?? "MEMBER"}</span>
              </div>
            </div>
          </div>
        </header>

        <main className="page-main">
          <div className="page-intro-row">
            <div>
              <p className="page-overline">YOUR SPACE / {pageInfo.title.toUpperCase()}</p>
              <h1 className="page-title">{pageInfo.title}</h1>
              <p className="page-subtitle">{pageInfo.subtitle}</p>
            </div>
            <div className="page-intro-meta">
              <span className="date-chip">{new Intl.DateTimeFormat("en-US", { weekday: "short", month: "short", day: "numeric" }).format(new Date())}</span>
            </div>
          </div>
          <Outlet />
        </main>
        <footer className="app-footer">
          <span>STACKVEIL / OPERATIONS CONSOLE</span>
          <span>BUILT FOR STEADY PROGRESS <i /></span>
        </footer>
      </div>

      <Dialog open={commandOpen} onOpenChange={setCommandOpen}>
        <DialogContent className="command-dialog">
          <DialogHeader>
            <DialogTitle>Jump to a workspace view</DialogTitle>
            <DialogDescription>Search projects, people, finance, and settings.</DialogDescription>
          </DialogHeader>
          <div className="command-search">
            <Search size={16} />
            <input
              autoFocus
              name="workspace-search"
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              placeholder="Type a page name..."
            />
            <kbd>ESC</kbd>
          </div>
          <div className="command-results">
            {filteredItems.length ? filteredItems.map((item) => {
              const Icon = item.icon;
              return (
                <button
                  key={item.to}
                  className="command-result"
                  onClick={() => {
                    navigate(item.to);
                    setCommandOpen(false);
                    setQuery("");
                  }}
                >
                  <Icon size={16} />
                  <span>{item.title}</span>
                  <span className="command-result-hint">Open view</span>
                </button>
              );
            }) : <p className="command-empty">No workspace views match “{query}”.</p>}
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}
