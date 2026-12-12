import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import {
  ArrowUpRight,
  Check,
  ChevronDown,
  CircleAlert,
  Download,
  FilePlus2,
  Filter,
  FolderKanban,
  Inbox,
  LoaderCircle,
  Plus,
  Search,
  ShieldCheck,
  SlidersHorizontal,
  Sparkles,
  Users,
} from "lucide-react";
import { useMemo, useState } from "react";
import { useForm } from "react-hook-form";
import { Link } from "react-router-dom";
import { toast } from "sonner";
import { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from "recharts";
import { Badge } from "../../components/ui/badge";
import { Button } from "../../components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "../../components/ui/card";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
  DialogTrigger,
} from "../../components/ui/dialog";
import {
  apiErrorMessage,
  createRecord,
  getPage,
  getSummary,
  isDemoMode,
  markNotificationRead,
  updateStatus,
  updateUserRoles,
  updateUserStatus,
} from "../../lib/api";
import { formatCurrency, formatDate, formatRelative, initials, titleCase } from "../../lib/format";
import { useAuthStore } from "../../store/auth-store";
import { useUiStore } from "../../store/ui-store";
import type { Client, Project, TaskItem } from "../../types/api";

type ResourceKey =
  | "projects"
  | "clients"
  | "team"
  | "tasks"
  | "sprints"
  | "tickets"
  | "invoices"
  | "reports"
  | "notifications"
  | "audit"
  | "settings";

type Row = Record<string, unknown>;
type Column = { label: string; render: (row: Row) => React.ReactNode };
type Choice = { label: string; value: string };
type FormField = {
  key: string;
  label: string;
  type?: "text" | "email" | "password" | "number" | "date" | "textarea" | "select";
  placeholder?: string;
  required?: boolean;
  choices?: Choice[];
  full?: boolean;
};

const config = {
  projects: {
    path: "/projects",
    title: "Projects",
    noun: "project",
    description: "Track the work that is moving your clients forward.",
    createPermission: "projects.manage",
    searchKeys: ["name", "projectCode", "clientName", "ownerName"],
  },
  clients: {
    path: "/clients",
    title: "Clients",
    noun: "client",
    description: "Keep relationships, contacts, and active engagements in one place.",
    createPermission: "clients.manage",
    searchKeys: ["name", "companyName", "primaryContactName", "primaryContactEmail"],
  },
  team: {
    path: "/users",
    title: "Team",
    noun: "team member",
    description: "People, roles, and access across your workspace.",
    createPermission: "users.manage",
    searchKeys: ["displayName", "email", "roles"],
  },
  tasks: {
    path: "/tasks",
    title: "Tasks",
    noun: "task",
    description: "Make the next action clear, then keep it moving.",
    createPermission: "tasks.manage",
    searchKeys: ["title", "projectName", "assigneeName", "status"],
  },
  sprints: {
    path: "/sprints",
    title: "Sprints",
    noun: "sprint",
    description: "A focused window for the work your team can finish together.",
    createPermission: "",
    searchKeys: ["name", "projectName", "goal", "status"],
  },
  tickets: {
    path: "/tickets",
    title: "Tickets",
    noun: "ticket",
    description: "Give every client issue a clear owner and next step.",
    createPermission: "tickets.manage",
    searchKeys: ["subject", "projectName", "clientName", "status"],
  },
  invoices: {
    path: "/invoices",
    title: "Invoices",
    noun: "invoice",
    description: "Keep billing status and due dates easy to read.",
    createPermission: "invoices.manage",
    searchKeys: ["invoiceNumber", "clientName", "projectName", "status"],
  },
  notifications: {
    path: "/notifications",
    title: "Notifications",
    noun: "notification",
    description: "A low-noise inbox for updates that deserve your attention.",
    createPermission: "",
    searchKeys: ["title", "body", "notificationType"],
  },
  audit: {
    path: "/audit-logs",
    title: "Audit log",
    noun: "event",
    description: "A read-only trail of important workspace changes.",
    createPermission: "",
    searchKeys: ["actorName", "action", "entityType", "sourceIp"],
  },
} as const;

const taskStatusOptions = ["Todo", "InProgress", "Blocked", "Done"];
const ticketStatusOptions = ["New", "Open", "InProgress", "Resolved", "Closed"];
const invoiceStatusOptions = ["Draft", "Sent", "Paid", "Overdue", "Void"];
const chartColors = ["#aa80ff", "#6f50a8", "#413353", "#dbccff"];

export function WorkspacePage({ resource }: { resource: ResourceKey }) {
  if (resource === "reports") return <ReportsPage />;
  if (resource === "settings") return <SettingsPage />;
  return <CollectionPage resource={resource} />;
}

function CollectionPage({ resource }: { resource: Exclude<ResourceKey, "reports" | "settings"> }) {
  const queryClient = useQueryClient();
  const user = useAuthStore((state) => state.user);
  const definition = config[resource];
  const queryKey = ["resource", definition.path];
  const { data, isLoading, isError, error, refetch } = useQuery({
    queryKey,
    queryFn: () => getPage<Row>(definition.path, 1, 100),
  });
  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState("all");
  const canCreate = Boolean(user?.permissions.includes(definition.createPermission));

  const filteredRows = useMemo(() => {
    const records = data?.items ?? [];
    const normalized = search.trim().toLowerCase();
    return records.filter((row) => {
      const matchesSearch = !normalized || definition.searchKeys.some((key) => {
        const value = row[key];
        return Array.isArray(value)
          ? value.join(" ").toLowerCase().includes(normalized)
          : String(value ?? "").toLowerCase().includes(normalized);
      });
      const rowStatus = String(row.status ?? (row.isActive === false ? "Inactive" : row.isActive ? "Active" : ""));
      return matchesSearch && (statusFilter === "all" || rowStatus === statusFilter);
    });
  }, [data?.items, definition.searchKeys, search, statusFilter]);

  const statusOptions = useMemo(
    () => [...new Set((data?.items ?? []).map((row) => String(row.status ?? (row.isActive === false ? "Inactive" : row.isActive ? "Active" : ""))).filter(Boolean))],
    [data?.items],
  );

  const updateMutation = useMutation({
    mutationFn: ({ id, status }: { id: string; status: string }) =>
      updateStatus(definition.path, id, status),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey });
      void queryClient.invalidateQueries({ queryKey: ["dashboard"] });
      toast.success(`${definition.noun} status updated.`);
    },
    onError: (mutationError) => toast.error(apiErrorMessage(mutationError)),
  });

  const readMutation = useMutation({
    mutationFn: (id: string) => markNotificationRead(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["resource", "/notifications"] });
      void queryClient.invalidateQueries({ queryKey: ["notifications", "header"] });
      toast.success("Marked as read.");
    },
    onError: (mutationError) => toast.error(apiErrorMessage(mutationError)),
  });

  if (isLoading) return <LoadingCollection />;
  if (isError) return <ErrorCollection message={apiErrorMessage(error)} onRetry={() => void refetch()} />;

  const columns = getColumns(resource);
  const currentUserId = user?.id ?? "";

  return (
    <div className="workspace-page animate-enter">
      <div className="collection-toolbar">
        <div className="collection-toolbar-left">
          <label className="table-search">
            <Search size={15} />
            <span className="sr-only">Search {definition.title.toLowerCase()}</span>
            <input
              name={`${resource}-search`}
              value={search}
              onChange={(event) => setSearch(event.target.value)}
              placeholder={`Search ${definition.title.toLowerCase()}...`}
            />
            {search && <button aria-label="Clear search" onClick={() => setSearch("")}>×</button>}
          </label>
          <label className="filter-select">
            <Filter size={14} />
            <span className="sr-only">Filter by status</span>
            <select name="status-filter" value={statusFilter} onChange={(event) => setStatusFilter(event.target.value)}>
              <option value="all">All statuses</option>
              {statusOptions.map((status) => <option key={status} value={status}>{titleCase(status)}</option>)}
            </select>
            <ChevronDown size={13} />
          </label>
        </div>
        <div className="collection-toolbar-right">
          <span className="result-count">{filteredRows.length} <span>of {data?.totalCount ?? 0}</span></span>
          {resource === "audit" && (
            <Button variant="secondary" size="sm" onClick={() => exportCsv(filteredRows, "stackveil-audit-log.csv")}>
              <Download size={14} /> Export
            </Button>
          )}
          {canCreate && <CreateRecordDialog resource={resource} />}
        </div>
      </div>

      <Card className="table-card">
        <div className="table-scroll">
          <table className="data-table">
            <thead>
              <tr>
                {columns.map((column, index) => <th key={`${column.label}-${index}`}>{column.label}</th>)}
                {(resource === "tasks" || resource === "tickets" || resource === "invoices") && <th className="action-heading">Update</th>}
                {resource === "notifications" && <th className="action-heading">Action</th>}
                {resource === "team" && user?.permissions.includes("users.manage") && <th className="action-heading">Manage</th>}
              </tr>
            </thead>
            <tbody>
              {filteredRows.map((row) => (
                <tr key={String(row.id)}>
                  {columns.map((column, index) => <td key={`${column.label}-${index}`}>{column.render(row)}</td>)}
                  {(resource === "tasks" || resource === "tickets" || resource === "invoices") && (
                    <td className="action-cell">
                      <StatusSelect
                        current={String(row.status ?? "")}
                          options={getStatusOptions(resource, String(row.status ?? ""))}
                        disabled={!user?.permissions.includes(getManagePermission(resource)) || updateMutation.isPending}
                        onChange={(status) => updateMutation.mutate({ id: String(row.id), status })}
                      />
                    </td>
                  )}
                  {resource === "notifications" && (
                    <td className="action-cell">
                      {row.readAt ? <span className="read-label"><Check size={13} /> Read</span> : (
                        <Button variant="ghost" size="sm" disabled={readMutation.isPending} onClick={() => readMutation.mutate(String(row.id))}>
                          Mark read
                        </Button>
                      )}
                    </td>
                  )}
                  {resource === "team" && user?.permissions.includes("users.manage") && (
                    <td className="action-cell">
                      <UserManagementActions
                        userId={String(row.id)}
                        isActive={Boolean(row.isActive)}
                        roles={(row.roles as string[] | undefined) ?? []}
                        isSelf={String(row.id) === currentUserId}
                      />
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
          {filteredRows.length === 0 && (
            <div className="empty-state">
              <div className="empty-state-icon"><Inbox size={20} /></div>
              <strong>{search || statusFilter !== "all" ? "No matching records" : `No ${definition.title.toLowerCase()} yet`}</strong>
              <span>{search || statusFilter !== "all" ? "Try another search or clear the status filter." : `When ${definition.title.toLowerCase()} are added, they’ll show up here.`}</span>
              {!search && statusFilter === "all" && canCreate && <CreateRecordDialog resource={resource} compact />}
            </div>
          )}
        </div>
        <div className="table-footer">
          <span>Showing <strong>{filteredRows.length}</strong> of <strong>{data?.totalCount ?? 0}</strong> records</span>
          <span className="table-footer-note"><ShieldCheck size={13} /> Workspace access protected</span>
        </div>
      </Card>
    </div>
  );
}

function getColumns(resource: Exclude<ResourceKey, "reports" | "settings">): Column[] {
  switch (resource) {
    case "projects":
      return [
        { label: "PROJECT", render: (row) => <div className="primary-cell"><span className="project-glyph"><FolderKanban size={15} /></span><span><strong>{String(row.name)}</strong><small>{String(row.projectCode)}</small></span></div> },
        { label: "CLIENT", render: (row) => <span className="cell-muted">{String(row.clientName ?? "Internal")}</span> },
        { label: "OWNER", render: (row) => <PersonCell name={String(row.ownerName ?? "Unassigned")} /> },
        { label: "TARGET", render: (row) => <span className="cell-muted">{formatDate(String(row.targetEndDate ?? ""))}</span> },
        { label: "STATUS", render: (row) => <Badge value={String(row.status)} dot /> },
      ];
    case "clients":
      return [
        { label: "CLIENT", render: (row) => <div className="primary-cell"><span className="client-glyph">{initials(String(row.name))}</span><span><strong>{String(row.name)}</strong><small>{String(row.companyName ?? "Independent")}</small></span></div> },
        { label: "PRIMARY CONTACT", render: (row) => <div className="stack-cell"><strong>{String(row.primaryContactName ?? "—")}</strong><small>{String(row.primaryContactEmail ?? "No email")}</small></div> },
        { label: "PHONE", render: (row) => <span className="cell-muted">{String(row.phone ?? "—")}</span> },
        { label: "STATUS", render: (row) => <Badge value={String(row.status)} dot /> },
        { label: "ADDED", render: (row) => <span className="cell-muted">{formatDate(String(row.createdAt))}</span> },
      ];
    case "team":
      return [
        { label: "TEAM MEMBER", render: (row) => <PersonCell name={String(row.displayName)} sub={String(row.email)} /> },
        { label: "ROLE", render: (row) => <div className="role-list">{(row.roles as string[] ?? []).map((role) => <Badge value={titleCase(role)} key={role} />)}</div> },
        { label: "ACCESS", render: (row) => <Badge value={row.isActive ? "Active" : "Inactive"} dot /> },
        { label: "JOINED", render: (row) => <span className="cell-muted">{formatDate(String(row.createdAt))}</span> },
      ];
    case "tasks":
      return [
        { label: "TASK", render: (row) => <div className="stack-cell"><strong>{String(row.title)}</strong><small>{String(row.projectName)}</small></div> },
        { label: "ASSIGNEE", render: (row) => <PersonCell name={String(row.assigneeName ?? "Unassigned")} /> },
        { label: "DUE DATE", render: (row) => <span className={isPast(String(row.dueAt ?? "")) ? "cell-overdue" : "cell-muted"}>{formatDate(String(row.dueAt ?? ""))}</span> },
        { label: "PRIORITY", render: (row) => <Badge value={String(row.priority)} /> },
        { label: "STATUS", render: (row) => <Badge value={String(row.status)} dot /> },
      ];
    case "sprints":
      return [
        { label: "SPRINT", render: (row) => <div className="stack-cell"><strong>{String(row.name)}</strong><small>{String(row.goal ?? "No sprint goal")}</small></div> },
        { label: "PROJECT", render: (row) => <span className="cell-muted">{String(row.projectName)}</span> },
        { label: "WINDOW", render: (row) => <span className="cell-muted">{formatDate(String(row.startDate))} — {formatDate(String(row.endDate))}</span> },
        { label: "STATUS", render: (row) => <Badge value={String(row.status)} dot /> },
      ];
    case "tickets":
      return [
        { label: "TICKET", render: (row) => <div className="stack-cell"><strong>{String(row.subject)}</strong><small>#{String(row.ticketNumber)} · {String(row.projectName)}</small></div> },
        { label: "CLIENT", render: (row) => <span className="cell-muted">{String(row.clientName ?? "Internal")}</span> },
        { label: "PRIORITY", render: (row) => <Badge value={String(row.priority)} /> },
        { label: "STATUS", render: (row) => <Badge value={String(row.status)} dot /> },
        { label: "OPENED", render: (row) => <span className="cell-muted">{formatRelative(String(row.createdAt))}</span> },
      ];
    case "invoices":
      return [
        { label: "INVOICE", render: (row) => <div className="stack-cell"><strong className="mono-id">{String(row.invoiceNumber)}</strong><small>{String(row.projectName ?? "General services")}</small></div> },
        { label: "CLIENT", render: (row) => <span className="cell-main">{String(row.clientName)}</span> },
        { label: "AMOUNT", render: (row) => <strong className="amount-cell">{formatCurrency(Number(row.totalAmount), String(row.currencyCode))}</strong> },
        { label: "DUE DATE", render: (row) => <span className={String(row.status) === "Overdue" ? "cell-overdue" : "cell-muted"}>{formatDate(String(row.dueDate ?? ""))}</span> },
        { label: "STATUS", render: (row) => <Badge value={String(row.status)} dot /> },
      ];
    case "notifications":
      return [
        { label: "UPDATE", render: (row) => <div className="notification-cell"><span className={`notification-glyph ${row.readAt ? "" : "unread"}`}><Sparkles size={14} /></span><span><strong>{String(row.title)}</strong><small>{String(row.body)}</small></span></div> },
        { label: "TYPE", render: (row) => <span className="cell-muted">{titleCase(String(row.notificationType))}</span> },
        { label: "RECEIVED", render: (row) => <span className="cell-muted">{formatRelative(String(row.createdAt))}</span> },
      ];
    case "audit":
      return [
        { label: "EVENT", render: (row) => <div className="stack-cell"><strong>{titleCase(String(row.action))}</strong><small>{titleCase(String(row.entityType))} · {String(row.entityId ?? "—").slice(0, 8)}</small></div> },
        { label: "ACTOR", render: (row) => <PersonCell name={String(row.actorName ?? "System")} /> },
        { label: "SOURCE", render: (row) => <span className="mono-id cell-muted">{String(row.sourceIp ?? "—")}</span> },
        { label: "WHEN", render: (row) => <span className="cell-muted">{formatRelative(String(row.occurredAt))}</span> },
      ];
  }
}

function getStatusOptions(resource: "tasks" | "tickets" | "invoices", currentStatus: string) {
  if (resource === "tasks") return taskStatusOptions;
  if (resource === "tickets") return ticketStatusOptions;
  const allowedInvoiceTransitions: Record<string, string[]> = {
    Draft: ["Draft", "Sent", "Void"],
    Sent: ["Sent", "Paid", "Overdue", "Void"],
    Overdue: ["Overdue", "Paid", "Void"],
    Paid: ["Paid"],
    Void: ["Void"],
  };
  return allowedInvoiceTransitions[currentStatus] ?? invoiceStatusOptions;
}

function getManagePermission(resource: "tasks" | "tickets" | "invoices") {
  if (resource === "tasks") return "tasks.manage";
  if (resource === "tickets") return "tickets.manage";
  return "invoices.manage";
}

function StatusSelect({
  current,
  options,
  disabled,
  onChange,
}: {
  current: string;
  options: string[];
  disabled: boolean;
  onChange: (status: string) => void;
}) {
  return (
    <label className="status-select">
      <span className="sr-only">Change status</span>
      <select
        name="status"
        value={current}
        disabled={disabled}
        onChange={(event) => onChange(event.target.value)}
      >
        {options.map((status) => <option key={status} value={status}>{titleCase(status)}</option>)}
      </select>
      <ChevronDown size={12} />
    </label>
  );
}

function PersonCell({ name, sub }: { name: string; sub?: string }) {
  return (
    <div className="person-cell">
      <span className="avatar avatar-table">{initials(name)}</span>
      <span><strong>{name}</strong>{sub && <small>{sub}</small>}</span>
    </div>
  );
}

function CreateRecordDialog({
  resource,
  compact = false,
}: {
  resource: Exclude<ResourceKey, "reports" | "settings">;
  compact?: boolean;
}) {
  const queryClient = useQueryClient();
  const definition = config[resource];
  const [open, setOpen] = useState(false);
  const currentUser = useAuthStore((state) => state.user);
  const { data: projects } = useQuery({
    queryKey: ["resource", "/projects"],
    queryFn: () => getPage<Project>("/projects", 1, 100),
    enabled: ["tasks", "tickets"].includes(resource),
  });
  const { data: clients } = useQuery({
    queryKey: ["resource", "/clients"],
    queryFn: () => getPage<Client>("/clients", 1, 100),
    enabled: ["invoices", "projects"].includes(resource),
  });
  const fields = getFormFields(resource, projects?.items ?? [], clients?.items ?? []);
  const formSchema = z.object(
    Object.fromEntries(fields.map((field) => [
      field.key,
      getFieldSchema(field),
    ])),
  );
  const form = useForm<Record<string, string>>({
    resolver: zodResolver(formSchema),
    defaultValues: Object.fromEntries(fields.map((field) => [field.key, ""])),
  });
  const mutation = useMutation({
    mutationFn: (values: Record<string, string>) =>
      createRecord(definition.path, normalizeForm(resource, values, currentUser?.id ?? "")),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["resource", definition.path] });
      void queryClient.invalidateQueries({ queryKey: ["dashboard"] });
      toast.success(`${definition.noun} created.`);
      setOpen(false);
      form.reset();
    },
    onError: (error) => toast.error(apiErrorMessage(error)),
  });

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button size={compact ? "sm" : "default"}><Plus size={16} /> {compact ? `Add ${definition.noun}` : `New ${definition.noun}`}</Button>
      </DialogTrigger>
      <DialogContent>
        <DialogHeader>
          <p className="eyebrow">WORKSPACE / NEW RECORD</p>
          <DialogTitle>Create {definition.noun}</DialogTitle>
          <DialogDescription>Keep the details concise. You can refine the record later.</DialogDescription>
        </DialogHeader>
        <form className="record-form" onSubmit={form.handleSubmit((values) => mutation.mutate(values))}>
          <div className="record-form-grid">
            {fields.map((field) => (
              <label className={`record-field ${field.full ? "field-full" : ""}`} key={field.key}>
                <span>{field.label}{field.required && <i> *</i>}</span>
                {field.type === "select" ? (
                  <select {...form.register(field.key)} required={field.required}>
                    <option value="">Select {field.label.toLowerCase()}</option>
                    {field.choices?.map((choice) => <option value={choice.value} key={choice.value}>{choice.label}</option>)}
                  </select>
                ) : field.type === "textarea" ? (
                  <textarea rows={3} placeholder={field.placeholder} {...form.register(field.key)} />
                ) : (
                  <input
                    type={field.type ?? "text"}
                    placeholder={field.placeholder}
                    step={field.type === "number" ? "0.01" : undefined}
                    {...form.register(field.key)}
                    required={field.required}
                  />
                )}
                {form.formState.errors[field.key]?.message && (
                  <small className="field-error">{String(form.formState.errors[field.key]?.message)}</small>
                )}
              </label>
            ))}
          </div>
          {isDemoMode && <p className="demo-form-note">Preview data is stored in this browser session only.</p>}
          <div className="dialog-actions">
            <Button variant="ghost" type="button" onClick={() => setOpen(false)}>Cancel</Button>
            <Button type="submit" disabled={mutation.isPending}>
              {mutation.isPending && <LoaderCircle className="size-4 animate-spin" />}
              Create {definition.noun}
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}

function getFieldSchema(field: FormField) {
  if (field.type === "email") {
    const email = z.string().email("Enter a valid email address.");
    return field.required ? z.string().trim().min(1, `${field.label} is required.`).email("Enter a valid email address.") : z.union([z.literal(""), email]);
  }
  if (field.type === "password") return z.string().min(12, "Use at least 12 characters.");
  if (field.type === "number") {
    const amount = z.string().regex(/^\d+(\.\d{1,2})?$/, "Enter an amount with up to two decimals.");
    return field.required ? z.string().trim().min(1, `${field.label} is required.`).regex(/^\d+(\.\d{1,2})?$/, "Enter an amount with up to two decimals.") : z.union([z.literal(""), amount]);
  }
  return field.required ? z.string().trim().min(1, `${field.label} is required.`) : z.string();
}

function UserManagementActions({
  userId,
  isActive,
  roles,
  isSelf,
}: {
  userId: string;
  isActive: boolean;
  roles: string[];
  isSelf: boolean;
}) {
  const queryClient = useQueryClient();
  const statusMutation = useMutation({
    mutationFn: () => updateUserStatus(userId, !isActive),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["resource", "/users"] });
      toast.success(isActive ? "Account deactivated; active refresh sessions revoked." : "Account reactivated.");
    },
    onError: (error) => toast.error(apiErrorMessage(error)),
  });

  return (
    <div className="user-manage-actions">
      <RoleEditor userId={userId} roles={roles} />
      <Button
        variant="ghost"
        size="sm"
        disabled={isSelf || statusMutation.isPending}
        onClick={() => statusMutation.mutate()}
      >
        {statusMutation.isPending ? "Saving..." : isActive ? "Deactivate" : "Reactivate"}
      </Button>
    </div>
  );
}

function RoleEditor({ userId, roles }: { userId: string; roles: string[] }) {
  const queryClient = useQueryClient();
  const [open, setOpen] = useState(false);
  const [selectedRoles, setSelectedRoles] = useState(roles);
  const roleOptions = ["admin", "manager", "developer", "viewer"];
  const mutation = useMutation({
    mutationFn: () => updateUserRoles(userId, selectedRoles),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: ["resource", "/users"] });
      toast.success("User roles updated.");
      setOpen(false);
    },
    onError: (error) => toast.error(apiErrorMessage(error)),
  });

  return (
    <Dialog
      open={open}
      onOpenChange={(nextOpen) => {
        setOpen(nextOpen);
        if (nextOpen) setSelectedRoles(roles);
      }}
    >
      <DialogTrigger asChild><Button variant="secondary" size="sm">Roles</Button></DialogTrigger>
      <DialogContent>
        <DialogHeader>
          <p className="eyebrow">ACCESS CONTROL</p>
          <DialogTitle>Manage user roles</DialogTitle>
          <DialogDescription>Roles define which workspace actions this person can access.</DialogDescription>
        </DialogHeader>
        <div className="role-check-list">
          {roleOptions.map((role) => (
            <label key={role} className="role-check">
              <input
                type="checkbox"
                name={`user-${userId}-role`}
                checked={selectedRoles.includes(role)}
                onChange={(event) => {
                  setSelectedRoles((current) =>
                    event.target.checked
                      ? [...current, role]
                      : current.filter((value) => value !== role),
                  );
                }}
              />
              <span><strong>{titleCase(role)}</strong><small>{roleDescription(role)}</small></span>
            </label>
          ))}
        </div>
        <div className="dialog-actions">
          <Button variant="ghost" onClick={() => setOpen(false)}>Cancel</Button>
          <Button disabled={!selectedRoles.length || mutation.isPending} onClick={() => mutation.mutate()}>
            {mutation.isPending ? "Saving..." : "Save roles"}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}

function roleDescription(role: string) {
  const descriptions: Record<string, string> = {
    admin: "Manage users, roles, and all workspace areas.",
    manager: "Manage projects, clients, work, and invoices.",
    developer: "Manage tasks and tickets across projects.",
    viewer: "View workspace records without making changes.",
  };
  return descriptions[role] ?? "Workspace role";
}

function getFormFields(
  resource: Exclude<ResourceKey, "reports" | "settings">,
  projects: Project[],
  clients: Client[],
): FormField[] {
  switch (resource) {
    case "clients":
      return [
        { key: "name", label: "Client name", required: true, placeholder: "e.g. Northstar Labs" },
        { key: "companyName", label: "Company", placeholder: "Legal or billing name" },
        { key: "primaryContactName", label: "Primary contact", placeholder: "Full name" },
        { key: "primaryContactEmail", label: "Contact email", type: "email", placeholder: "name@company.com" },
        { key: "phone", label: "Phone", placeholder: "Optional" },
      ];
    case "projects":
      return [
        { key: "name", label: "Project name", required: true, placeholder: "e.g. Customer portal" },
        { key: "projectCode", label: "Project code", required: true, placeholder: "e.g. NOVA-25" },
        { key: "clientId", label: "Client", type: "select", choices: clients.map((client) => ({ label: client.name, value: client.id })) },
      ];
    case "tasks":
      return [
        { key: "title", label: "Task title", required: true, placeholder: "What needs to happen?", full: true },
        { key: "projectId", label: "Project", type: "select", required: true, choices: projects.map((project) => ({ label: `${project.projectCode} · ${project.name}`, value: project.id })), full: true },
      ];
    case "tickets":
      return [
        { key: "subject", label: "Ticket subject", required: true, placeholder: "Summarize the issue", full: true },
        { key: "projectId", label: "Project", type: "select", required: true, choices: projects.map((project) => ({ label: `${project.projectCode} · ${project.name}`, value: project.id })), full: true },
        { key: "description", label: "Description", type: "textarea", required: true, placeholder: "Add the details the team needs.", full: true },
      ];
    case "invoices":
      return [
        { key: "invoiceNumber", label: "Invoice number", required: true, placeholder: "e.g. SV-0201" },
        { key: "clientId", label: "Client", type: "select", required: true, choices: clients.map((client) => ({ label: client.name, value: client.id })) },
        { key: "subtotal", label: "Subtotal (USD)", type: "number", required: true, placeholder: "0.00" },
        { key: "taxAmount", label: "Tax (USD)", type: "number", placeholder: "0.00" },
      ];
    case "team":
      return [
        { key: "displayName", label: "Full name", required: true, placeholder: "e.g. Taylor Green" },
        { key: "email", label: "Work email", type: "email", required: true, placeholder: "taylor@company.com" },
        { key: "password", label: "Temporary password", type: "password", required: true, placeholder: "At least 12 characters", full: true },
        { key: "role", label: "Role", type: "select", required: true, choices: [{ label: "Viewer", value: "viewer" }, { label: "Developer", value: "developer" }, { label: "Manager", value: "manager" }, { label: "Admin", value: "admin" }] },
      ];
    default:
      return [];
  }
}

function normalizeForm(
  resource: Exclude<ResourceKey, "reports" | "settings">,
  values: Record<string, string>,
  currentUserId: string,
): Record<string, unknown> {
  switch (resource) {
    case "clients":
      return {
        name: values.name.trim(),
        companyName: values.companyName || null,
        primaryContactName: values.primaryContactName || null,
        primaryContactEmail: values.primaryContactEmail || null,
        phone: values.phone || null,
        status: "Active",
        notes: null,
      };
    case "projects":
      return {
        clientId: values.clientId || null,
        ownerUserId: currentUserId,
        projectCode: values.projectCode.trim().toUpperCase(),
        name: values.name.trim(),
        description: null,
        status: "Planned",
        startDate: null,
        targetEndDate: null,
      };
    case "tasks":
      return {
        projectId: values.projectId,
        sprintId: null,
        assigneeUserId: null,
        title: values.title.trim(),
        description: null,
        status: "Todo",
        priority: "Medium",
        dueAt: null,
      };
    case "tickets":
      return {
        projectId: values.projectId,
        clientId: null,
        subject: values.subject.trim(),
        description: values.description.trim(),
        priority: "Medium",
      };
    case "invoices":
      return {
        clientId: values.clientId,
        projectId: null,
        invoiceNumber: values.invoiceNumber.trim().toUpperCase(),
        currencyCode: "USD",
        subtotal: Number(values.subtotal),
        taxAmount: Number(values.taxAmount || 0),
        dueDate: null,
      };
    case "team":
      return {
        email: values.email.trim(),
        displayName: values.displayName.trim(),
        password: values.password,
        roleKeys: [values.role],
      };
    default:
      throw new Error(`Creating ${resource} is not supported.`);
  }
}

function exportCsv(rows: Row[], filename: string) {
  if (!rows.length) {
    toast.info("There are no records to export.");
    return;
  }
  const columns = [...new Set(rows.flatMap((row) => Object.keys(row)))];
  const escape = (value: unknown) => `"${String(value ?? "").replaceAll('"', '""')}"`;
  const content = [
    columns.map(escape).join(","),
    ...rows.map((row) => columns.map((column) => escape(row[column])).join(",")),
  ].join("\r\n");
  const url = URL.createObjectURL(new Blob([content], { type: "text/csv;charset=utf-8" }));
  const link = document.createElement("a");
  link.href = url;
  link.download = filename;
  link.click();
  window.setTimeout(() => URL.revokeObjectURL(url), 0);
}

function isPast(value: string) {
  return Boolean(value && new Date(value).getTime() < Date.now());
}

function LoadingCollection() {
  return (
    <div className="workspace-page">
      <div className="loading-table">
        {[0, 1, 2, 3, 4].map((row) => <div className="loading-row" key={row}><span /><span /><span /><span /></div>)}
      </div>
    </div>
  );
}

function ErrorCollection({ message, onRetry }: { message: string; onRetry: () => void }) {
  return (
    <div className="error-state" role="alert">
      <CircleAlert size={20} />
      <div><strong>We couldn’t load this view.</strong><span>{message}</span></div>
      <Button variant="secondary" size="sm" onClick={onRetry}>Try again</Button>
    </div>
  );
}

function ReportsPage() {
  const summaryQuery = useQuery({ queryKey: ["dashboard"], queryFn: getSummary });
  const tasksQuery = useQuery({ queryKey: ["resource", "/tasks"], queryFn: () => getPage<TaskItem>("/tasks") });
  const projectsQuery = useQuery({ queryKey: ["resource", "/projects"], queryFn: () => getPage<Project>("/projects") });
  const summary = summaryQuery.data;
  const taskItems = tasksQuery.data?.items ?? [];
  const projectItems = projectsQuery.data?.items ?? [];
  const taskDistribution = taskStatusOptions.map((status) => ({
    name: titleCase(status),
    total: taskItems.filter((task) => task.status === status).length,
  }));
  const projectsByStatus = ["Active", "Planned", "OnHold", "Completed"].map((status) => ({
    name: titleCase(status),
    total: projectItems.filter((project) => project.status === status).length,
  }));

  return (
    <div className="workspace-page animate-enter report-layout">
      <div className="report-cards">
        <MetricTile label="Active projects" value={summary?.activeProjects ?? "—"} icon={<FolderKanban size={16} />} tone="violet" />
        <MetricTile label="Open tasks" value={summary?.openTasks ?? "—"} icon={<Check size={16} />} tone="blue" />
        <MetricTile label="Unresolved tickets" value={summary?.unresolvedTickets ?? "—"} icon={<CircleAlert size={16} />} tone="amber" />
        <MetricTile label="Open invoices" value={summary?.outstandingInvoices ?? "—"} icon={<FilePlus2 size={16} />} tone="green" />
      </div>
      <div className="report-grid">
        <Card>
          <CardHeader>
            <div><CardTitle>Task distribution</CardTitle><CardDescription>Current workload by status</CardDescription></div>
            <span className="chart-caption">LIVE SNAPSHOT</span>
          </CardHeader>
          <CardContent className="chart-card-content">
            <div className="report-chart">
              <ResponsiveContainer width="100%" height="100%">
                <BarChart data={taskDistribution} margin={{ top: 4, right: 4, left: -22, bottom: 0 }}>
                  <CartesianGrid stroke="rgba(255,255,255,.055)" vertical={false} />
                  <XAxis dataKey="name" tick={{ fill: "#85808e", fontSize: 10 }} axisLine={false} tickLine={false} />
                  <YAxis allowDecimals={false} tick={{ fill: "#77717f", fontSize: 10 }} axisLine={false} tickLine={false} />
                  <Tooltip cursor={{ fill: "rgba(255,255,255,.035)" }} contentStyle={{ background: "#17131f", border: "1px solid rgba(255,255,255,.1)", borderRadius: 10, color: "#f6f1ff" }} />
                  <Bar dataKey="total" fill="#aa80ff" radius={[4, 4, 0, 0]} maxBarSize={38} />
                </BarChart>
              </ResponsiveContainer>
            </div>
          </CardContent>
        </Card>
        <Card>
          <CardHeader>
            <div><CardTitle>Project portfolio</CardTitle><CardDescription>Where the work stands today</CardDescription></div>
          </CardHeader>
          <CardContent className="portfolio-content">
            <div className="portfolio-chart">
              <ResponsiveContainer width="100%" height="100%">
                <PieChart>
                  <Pie data={projectsByStatus} dataKey="total" nameKey="name" innerRadius={58} outerRadius={82} paddingAngle={4} stroke="none">
                    {projectsByStatus.map((entry, index) => <Cell key={entry.name} fill={chartColors[index]} />)}
                  </Pie>
                  <Tooltip contentStyle={{ background: "#17131f", border: "1px solid rgba(255,255,255,.1)", borderRadius: 10, color: "#f6f1ff" }} />
                </PieChart>
              </ResponsiveContainer>
              <div className="portfolio-total"><strong>{projectItems.length}</strong><span>projects</span></div>
            </div>
            <div className="portfolio-legend">
              {projectsByStatus.map((item, index) => (
                <div key={item.name}><span><i style={{ backgroundColor: chartColors[index] }} />{item.name}</span><strong>{item.total}</strong></div>
              ))}
            </div>
          </CardContent>
        </Card>
      </div>
      <Card className="report-note">
        <CardContent className="report-note-content">
          <div className="report-note-icon"><SlidersHorizontal size={17} /></div>
          <div><strong>Reports use current workspace records</strong><span>No synthetic trend data is shown. Add activity over time to build richer reporting.</span></div>
          <span className="report-note-live"><span /> DATA CONNECTED</span>
        </CardContent>
      </Card>
    </div>
  );
}

function SettingsPage() {
  const user = useAuthStore((state) => state.user);
  const compactMode = useUiStore((state) => state.compactMode);
  const toggleCompactMode = useUiStore((state) => state.toggleCompactMode);
  return (
    <div className="workspace-page animate-enter settings-layout">
      <div className="settings-column">
        <Card>
          <CardHeader><div><CardTitle>Personal profile</CardTitle><CardDescription>Your current workspace identity.</CardDescription></div><Users size={17} className="card-heading-icon" /></CardHeader>
          <CardContent>
            <div className="settings-profile">
              <span className="avatar avatar-settings">{initials(user?.displayName ?? "SV")}</span>
              <div><strong>{user?.displayName ?? "Workspace user"}</strong><span>{user?.email}</span></div>
              <Badge value={titleCase(user?.roles[0] ?? "Member")} />
            </div>
          </CardContent>
        </Card>
        <Card>
          <CardHeader><div><CardTitle>Workspace preferences</CardTitle><CardDescription>Shape the interface around your day.</CardDescription></div><SlidersHorizontal size={17} className="card-heading-icon" /></CardHeader>
          <CardContent className="settings-options">
            <div className="settings-option"><div><strong>Compact tables</strong><span>Reduce row spacing for denser lists.</span></div><button className={`switch ${compactMode ? "on" : ""}`} role="switch" aria-checked={compactMode} onClick={toggleCompactMode}><span /></button></div>
            <div className="settings-option"><div><strong>Preview data</strong><span>Use local demo records for walkthroughs.</span></div><Badge value={isDemoMode ? "Active" : "Inactive"} dot /></div>
          </CardContent>
        </Card>
        <Card>
          <CardHeader><div><CardTitle>Session security</CardTitle><CardDescription>How this workspace protects access.</CardDescription></div><ShieldCheck size={17} className="card-heading-icon" /></CardHeader>
          <CardContent className="security-list">
            <div><span>Authentication</span><strong>Short-lived access token</strong></div>
            <div><span>Session renewal</span><strong>Secure, HttpOnly cookie</strong></div>
            <div><span>Your permissions</span><strong>{user?.permissions.length ?? 0} granted</strong></div>
          </CardContent>
        </Card>
      </div>
      <div className="settings-aside">
        <div className="settings-aside-art"><div className="settings-art-ring" /><Sparkles size={20} /></div>
        <p className="eyebrow">A QUIETER WORKDAY</p>
        <h3>Your workspace,<br />in good order.</h3>
        <p>StackVeil keeps the things that matter visible, and the noise somewhere else.</p>
        <Link to="/reports" className="settings-link">See workspace signals <ArrowUpRight size={14} /></Link>
      </div>
    </div>
  );
}

function MetricTile({
  icon,
  label,
  value,
  tone,
}: {
  icon: React.ReactNode;
  label: string;
  value: string | number;
  tone: string;
}) {
  return (
    <Card className="metric-tile">
      <div className={`metric-icon ${tone}`}>{icon}</div>
      <span className="metric-label">{label}</span>
      <strong className="metric-value">{value}</strong>
      <span className="metric-footnote"><ArrowUpRight size={12} /> Current workspace</span>
    </Card>
  );
}

