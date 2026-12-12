import { useQuery } from "@tanstack/react-query";
import {
  ArrowRight,
  ArrowUpRight,
  CalendarDays,
  CheckCircle2,
  CircleAlert,
  Clock3,
  FileText,
  FolderKanban,
  Layers3,
  ListTodo,
  Sparkles,
  Ticket,
} from "lucide-react";
import {
  Area,
  AreaChart,
  CartesianGrid,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { Link } from "react-router-dom";
import { Badge } from "../../components/ui/badge";
import { Button } from "../../components/ui/button";
import { Card, CardContent, CardHeader, CardTitle } from "../../components/ui/card";
import { getPage, getSummary, isDemoMode } from "../../lib/api";
import { formatCurrency, formatDate, formatRelative } from "../../lib/format";
import { useAuthStore } from "../../store/auth-store";
import type {
  ManagedUser,
  NotificationItem,
  Project,
  TaskItem,
} from "../../types/api";

const taskColors: Record<string, string> = {
  Todo: "#665083",
  InProgress: "#aa80ff",
  Blocked: "#e58991",
  Done: "#89c9a7",
};

export function OverviewPage() {
  const user = useAuthStore((state) => state.user);
  const summaryQuery = useQuery({ queryKey: ["dashboard"], queryFn: getSummary });
  const projectsQuery = useQuery({ queryKey: ["resource", "/projects"], queryFn: () => getPage<Project>("/projects", 1, 100) });
  const tasksQuery = useQuery({ queryKey: ["resource", "/tasks"], queryFn: () => getPage<TaskItem>("/tasks", 1, 100) });
  const noticesQuery = useQuery({ queryKey: ["notifications", "header"], queryFn: () => getPage<NotificationItem>("/notifications", 1, 100) });
  const teamQuery = useQuery({ queryKey: ["resource", "/users"], queryFn: () => getPage<ManagedUser>("/users", 1, 100) });

  const summary = summaryQuery.data;
  const tasks = tasksQuery.data?.items ?? [];
  const projects = projectsQuery.data?.items ?? [];
  const notifications = noticesQuery.data?.items ?? [];
  const team = teamQuery.data?.items ?? [];
  const activeTeam = team.filter((member) => member.isActive);
  const taskDistribution = ["Todo", "InProgress", "Blocked", "Done"].map((status) => ({
    status,
    count: tasks.filter((task) => task.status === status).length,
  }));
  const dueSoon = tasks
    .filter((task) => task.status !== "Done" && task.dueAt)
    .sort((left, right) => new Date(left.dueAt ?? 0).getTime() - new Date(right.dueAt ?? 0).getTime())
    .slice(0, 4);
  const recentProjects = projects.slice(0, 4);
  const unread = notifications.filter((notification) => !notification.readAt);
  const totalsByCurrency = summary?.outstandingByCurrency ?? [];

  if (summaryQuery.isLoading) return <OverviewSkeleton />;
  if (summaryQuery.isError) {
    return (
      <div className="overview-error" role="alert">
        <CircleAlert size={18} />
        <div><strong>Workspace data couldn’t load.</strong><span>Check your connection and try the dashboard again.</span></div>
        <Button size="sm" variant="secondary" onClick={() => void summaryQuery.refetch()}>Retry</Button>
      </div>
    );
  }

  return (
    <div className="overview-layout animate-enter">
      <section className="welcome-panel">
        <div className="welcome-copy">
          <div className="welcome-overline"><span className="welcome-spark"><Sparkles size={13} /></span> A CLEARER VIEW OF THE WORK</div>
          <h2>Good to see you, <span>{firstName(user?.displayName ?? "there")}.</span></h2>
          <p>Here’s what’s moving across your workspace today.</p>
        </div>
        <div className="welcome-right">
          <div className="welcome-date"><CalendarDays size={14} />{new Intl.DateTimeFormat("en-US", { weekday: "long", month: "long", day: "numeric" }).format(new Date())}</div>
          <Button asChild variant="secondary" size="sm"><Link to="/projects">View projects <ArrowRight size={14} /></Link></Button>
        </div>
        <div className="welcome-glow" aria-hidden="true" />
      </section>

      {isDemoMode && (
        <div className="demo-banner">
          <span><span className="demo-banner-dot" /> PREVIEW WORKSPACE</span>
          Sample records are local to this browser session.
          <span className="demo-banner-note">LIVE API MODE AVAILABLE</span>
        </div>
      )}

      <section className="metric-grid" aria-label="Workspace summary">
        <MetricCard
          label="Active projects"
          value={summary?.activeProjects ?? 0}
          detail={`${projects.length} total in view`}
          icon={<FolderKanban size={17} />}
          color="violet"
          href="/projects"
        />
        <MetricCard
          label="Open tasks"
          value={summary?.openTasks ?? 0}
          detail="Needs a next step"
          icon={<ListTodo size={17} />}
          color="blue"
          href="/tasks"
        />
        <MetricCard
          label="Unresolved tickets"
          value={summary?.unresolvedTickets ?? 0}
          detail="Across active clients"
          icon={<Ticket size={17} />}
          color="amber"
          href="/tickets"
        />
        <Card className="metric-card invoice-metric">
          <div className="metric-topline">
            <div className="metric-icon green"><FileText size={17} /></div>
            <Link to="/invoices" className="metric-open" aria-label="View invoices"><ArrowUpRight size={14} /></Link>
          </div>
          <span className="metric-label">Outstanding invoices</span>
          <div className="invoice-value-row">
            <strong className="metric-value">{summary?.outstandingInvoices ?? 0}</strong>
            {totalsByCurrency.length > 0 && (
              <span className="invoice-total">
                {totalsByCurrency.map((amount) => formatCurrency(amount.amount, amount.currencyCode)).join(" · ")}
              </span>
            )}
          </div>
          <span className="metric-footnote"><span className="metric-footnote-dot" /> Review due dates</span>
        </Card>
      </section>

      <section className="dashboard-main-grid">
        <Card className="delivery-card">
          <CardHeader>
            <div>
              <div className="card-overline">DELIVERY SIGNAL</div>
              <CardTitle>Work in progress</CardTitle>
            </div>
            <span className="chart-period"><span /> CURRENT SNAPSHOT</span>
          </CardHeader>
          <CardContent>
            <div className="work-chart">
              <ResponsiveContainer width="100%" height="100%">
                <AreaChart data={taskDistribution} margin={{ top: 8, right: 4, left: -22, bottom: 0 }}>
                  <defs>
                    <linearGradient id="workFill" x1="0" x2="0" y1="0" y2="1">
                      <stop offset="0%" stopColor="#aa80ff" stopOpacity={0.28} />
                      <stop offset="92%" stopColor="#aa80ff" stopOpacity={0.015} />
                    </linearGradient>
                  </defs>
                  <CartesianGrid stroke="rgba(255,255,255,.055)" vertical={false} />
                  <XAxis dataKey="status" tick={{ fill: "#86808e", fontSize: 10 }} tickFormatter={(value: string) => value.replace("InProgress", "In progress")} axisLine={false} tickLine={false} />
                  <YAxis allowDecimals={false} tick={{ fill: "#77717f", fontSize: 10 }} axisLine={false} tickLine={false} />
                  <Tooltip
                    cursor={{ stroke: "rgba(255,255,255,.18)", strokeDasharray: "4 4" }}
                    contentStyle={{ background: "#17131f", border: "1px solid rgba(255,255,255,.1)", borderRadius: 10, color: "#f6f1ff" }}
                    labelFormatter={(value) => String(value).replace("InProgress", "In progress")}
                  />
                  <Area type="monotone" dataKey="count" stroke="#b899ff" strokeWidth={2} fill="url(#workFill)" activeDot={{ r: 4, fill: "#d8c6ff", strokeWidth: 0 }} />
                </AreaChart>
              </ResponsiveContainer>
            </div>
            <div className="task-legend">
              {taskDistribution.map((item) => (
                <div key={item.status}><i style={{ backgroundColor: taskColors[item.status] }} /><span>{item.status.replace("InProgress", "In progress")}</span><strong>{item.count}</strong></div>
              ))}
            </div>
          </CardContent>
        </Card>

        <Card className="focus-card">
          <CardHeader>
            <div>
              <div className="card-overline">NEXT UP</div>
              <CardTitle>Coming due</CardTitle>
            </div>
            <Link to="/tasks" className="text-icon-link" aria-label="View all tasks"><ArrowUpRight size={15} /></Link>
          </CardHeader>
          <CardContent className="focus-list">
            {dueSoon.length ? dueSoon.map((task, index) => (
              <div className="focus-item" key={task.id}>
                <span className={`focus-index ${task.priority === "Urgent" ? "urgent" : ""}`}>{String(index + 1).padStart(2, "0")}</span>
                <div className="focus-item-main">
                  <strong>{task.title}</strong>
                  <span>{task.projectName} <i /> {task.assigneeName ?? "Unassigned"}</span>
                </div>
                <div className="focus-due">
                  <span className={isPast(task.dueAt) ? "due-over" : ""}><Clock3 size={12} />{formatDate(task.dueAt)}</span>
                  <Badge value={task.priority} />
                </div>
              </div>
            )) : (
              <div className="focus-empty"><CheckCircle2 size={20} /><strong>Nothing urgent is waiting.</strong><span>Tasks with due dates will appear here.</span></div>
            )}
            <Link to="/tasks" className="focus-view-all">View all tasks <ArrowRight size={13} /></Link>
          </CardContent>
        </Card>
      </section>

      <section className="dashboard-lower-grid">
        <Card className="projects-card">
          <CardHeader>
            <div>
              <div className="card-overline">IN MOTION</div>
              <CardTitle>Recent projects</CardTitle>
            </div>
            <Link to="/projects" className="text-link">All projects <ArrowRight size={13} /></Link>
          </CardHeader>
          <CardContent className="recent-project-list">
            {recentProjects.map((project, index) => (
              <div className="recent-project" key={project.id}>
                <div className={`project-marker marker-${index + 1}`}><Layers3 size={15} /></div>
                <div className="recent-project-copy"><strong>{project.name}</strong><span>{project.clientName ?? "Internal"} <i /> {project.projectCode}</span></div>
                <div className="project-target"><span>Target</span><strong>{formatDate(project.targetEndDate)}</strong></div>
                <Badge value={project.status} dot />
              </div>
            ))}
            {recentProjects.length === 0 && <div className="compact-empty">No projects yet. Create one to get started.</div>}
          </CardContent>
        </Card>

        <Card className="activity-card">
          <CardHeader>
            <div>
              <div className="card-overline">RECENT SIGNALS</div>
              <CardTitle>Activity</CardTitle>
            </div>
            {unread.length > 0 && <span className="unread-count">{unread.length} NEW</span>}
          </CardHeader>
          <CardContent className="activity-list">
            {notifications.slice(0, 4).map((notification) => (
              <div className={`activity-item ${notification.readAt ? "" : "unread"}`} key={notification.id}>
                <span className="activity-icon"><Sparkles size={13} /></span>
                <div className="activity-copy"><strong>{notification.title}</strong><span>{notification.body}</span><small>{formatRelative(notification.createdAt)}</small></div>
                {!notification.readAt && <span className="activity-unread-dot" />}
              </div>
            ))}
            {notifications.length === 0 && <div className="compact-empty">No recent updates.</div>}
            <Link to="/notifications" className="focus-view-all">Open notifications <ArrowRight size={13} /></Link>
          </CardContent>
        </Card>
      </section>

      <section className="dashboard-footnote">
        <div><span className="footnote-beacon" /><strong>Workspace health looks good.</strong><span>Team members active: {activeTeam.length} / {team.length}</span></div>
        <Link to="/reports">Explore workspace report <ArrowRight size={13} /></Link>
      </section>
    </div>
  );
}

function MetricCard({
  label,
  value,
  detail,
  icon,
  color,
  href,
}: {
  label: string;
  value: number;
  detail: string;
  icon: React.ReactNode;
  color: string;
  href: string;
}) {
  return (
    <Card className="metric-card">
      <div className="metric-topline">
        <div className={`metric-icon ${color}`}>{icon}</div>
        <Link to={href} className="metric-open" aria-label={`View ${label.toLowerCase()}`}><ArrowUpRight size={14} /></Link>
      </div>
      <span className="metric-label">{label}</span>
      <strong className="metric-value">{value}</strong>
      <span className="metric-footnote"><span className="metric-footnote-dot" />{detail}</span>
    </Card>
  );
}

function OverviewSkeleton() {
  return (
    <div className="overview-layout">
      <div className="skeleton welcome-skeleton" />
      <div className="skeleton-metrics">{[0, 1, 2, 3].map((item) => <div className="skeleton" key={item} />)}</div>
      <div className="skeleton-body"><div className="skeleton" /><div className="skeleton" /></div>
    </div>
  );
}

function firstName(displayName: string) {
  return displayName.split(/\s+/)[0] || "there";
}

function isPast(value: string | null) {
  return Boolean(value && new Date(value).getTime() < Date.now());
}

