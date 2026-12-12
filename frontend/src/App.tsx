import { lazy, Suspense } from "react";
import { BrowserRouter, Navigate, Route, Routes } from "react-router-dom";
import { AuthBootstrap } from "./features/auth/auth-bootstrap";
import { PermissionGate, ProtectedRoute } from "./routes/protected-route";

const AuthPages = lazy(() => import("./features/auth/auth-pages"));
const OverviewPage = lazy(() =>
  import("./features/dashboard/overview-page").then((module) => ({ default: module.OverviewPage })),
);
const WorkspacePage = lazy(() =>
  import("./features/workspace/workspace-page").then((module) => ({ default: module.WorkspacePage })),
);
const AppLayout = lazy(() =>
  import("./layouts/app-layout").then((module) => ({ default: module.AppLayout })),
);

export default function App() {
  return (
    <BrowserRouter basename={import.meta.env.BASE_URL}>
      <AuthBootstrap>
        <Suspense fallback={<RouteLoading />}>
          <Routes>
            <Route path="/login" element={<AuthPages page="login" />} />
            <Route path="/forgot-password" element={<AuthPages page="forgot" />} />
            <Route element={<ProtectedRoute />}>
              <Route element={<AppLayout />}>
                <Route index element={<PermissionGate permission="dashboard.read"><OverviewPage /></PermissionGate>} />
                <Route path="projects" element={<PermissionGate permission="projects.read"><WorkspacePage resource="projects" /></PermissionGate>} />
                <Route path="clients" element={<PermissionGate permission="clients.read"><WorkspacePage resource="clients" /></PermissionGate>} />
                <Route path="team" element={<PermissionGate permission="users.read"><WorkspacePage resource="team" /></PermissionGate>} />
                <Route path="tasks" element={<PermissionGate permission="tasks.read"><WorkspacePage resource="tasks" /></PermissionGate>} />
                <Route path="sprints" element={<PermissionGate permission="tasks.read"><WorkspacePage resource="sprints" /></PermissionGate>} />
                <Route path="tickets" element={<PermissionGate permission="tickets.read"><WorkspacePage resource="tickets" /></PermissionGate>} />
                <Route path="invoices" element={<PermissionGate permission="invoices.read"><WorkspacePage resource="invoices" /></PermissionGate>} />
                <Route path="reports" element={<PermissionGate permission="dashboard.read"><WorkspacePage resource="reports" /></PermissionGate>} />
                <Route path="notifications" element={<WorkspacePage resource="notifications" />} />
                <Route path="audit-log" element={<PermissionGate permission="audit.read"><WorkspacePage resource="audit" /></PermissionGate>} />
                <Route path="settings" element={<WorkspacePage resource="settings" />} />
              </Route>
            </Route>
            <Route path="*" element={<Navigate to="/" replace />} />
          </Routes>
        </Suspense>
      </AuthBootstrap>
    </BrowserRouter>
  );
}

function RouteLoading() {
  return (
    <main className="grid min-h-screen place-items-center bg-canvas">
      <div className="flex items-center gap-3 text-sm text-muted-foreground" role="status">
        <span className="loading-orbit" />
        Loading workspace
      </div>
    </main>
  );
}
