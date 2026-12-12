import type {
  AuditLog,
  Client,
  DashboardSummary,
  Invoice,
  ManagedUser,
  NotificationItem,
  PageResult,
  Project,
  Sprint,
  TaskItem,
  TeamMember,
  Ticket,
} from "../types/api";
import { demoUser } from "../store/auth-store";

const now = new Date();
const daysAgo = (days: number) => new Date(now.getTime() - days * 86_400_000).toISOString();
const dateOnly = (daysFromNow: number) =>
  new Date(now.getTime() + daysFromNow * 86_400_000).toISOString().slice(0, 10);

const clients: Client[] = [
  {
    id: "client-northstar",
    name: "Northstar Labs",
    companyName: "Northstar Labs, Inc.",
    primaryContactName: "Maya Chen",
    primaryContactEmail: "maya@northstarlabs.com",
    phone: "+1 415 555 0184",
    status: "Active",
    createdAt: daysAgo(230),
  },
  {
    id: "client-arc",
    name: "Arcwell Health",
    companyName: "Arcwell Health Group",
    primaryContactName: "Jordan Lee",
    primaryContactEmail: "jordan@arcwell.health",
    phone: "+1 212 555 0138",
    status: "Active",
    createdAt: daysAgo(184),
  },
  {
    id: "client-fieldwork",
    name: "Fieldwork Studio",
    companyName: "Fieldwork Studio",
    primaryContactName: "Sam Rivera",
    primaryContactEmail: "sam@fieldwork.studio",
    phone: "+1 312 555 0119",
    status: "Prospect",
    createdAt: daysAgo(34),
  },
  {
    id: "client-meridian",
    name: "Meridian Capital",
    companyName: "Meridian Capital Partners",
    primaryContactName: "Amara Okafor",
    primaryContactEmail: "amara@meridiancap.com",
    phone: "+1 646 555 0146",
    status: "Active",
    createdAt: daysAgo(126),
  },
];

const projects: Project[] = [
  {
    id: "project-nova",
    clientId: clients[0].id,
    clientName: clients[0].name,
    ownerUserId: demoUser.id,
    ownerName: demoUser.displayName,
    projectCode: "NOVA-24",
    name: "Nova platform",
    description: "Rebuilding the customer analytics platform.",
    status: "Active",
    startDate: dateOnly(-78),
    targetEndDate: dateOnly(18),
    createdAt: daysAgo(78),
  },
  {
    id: "project-arcwell",
    clientId: clients[1].id,
    clientName: clients[1].name,
    ownerUserId: "user-jordan",
    ownerName: "Jordan Lee",
    projectCode: "ARC-08",
    name: "Patient portal",
    description: "A secure, calmer way to manage care.",
    status: "Active",
    startDate: dateOnly(-54),
    targetEndDate: dateOnly(32),
    createdAt: daysAgo(54),
  },
  {
    id: "project-ledger",
    clientId: clients[3].id,
    clientName: clients[3].name,
    ownerUserId: "user-amelia",
    ownerName: "Amelia Brooks",
    projectCode: "MER-12",
    name: "Ledger migration",
    description: "Modernizing reporting and reconciliation.",
    status: "OnHold",
    startDate: dateOnly(-30),
    targetEndDate: dateOnly(50),
    createdAt: daysAgo(30),
  },
  {
    id: "project-fieldwork",
    clientId: null,
    clientName: null,
    ownerUserId: demoUser.id,
    ownerName: demoUser.displayName,
    projectCode: "FW-03",
    name: "Fieldwork discovery",
    description: "Early-stage product discovery.",
    status: "Planned",
    startDate: dateOnly(14),
    targetEndDate: dateOnly(72),
    createdAt: daysAgo(8),
  },
];

const users: ManagedUser[] = [
  {
    id: demoUser.id,
    email: demoUser.email,
    displayName: demoUser.displayName,
    isActive: true,
    roles: ["admin"],
    createdAt: daysAgo(540),
  },
  {
    id: "user-jordan",
    email: "jordan.lee@stackveil.io",
    displayName: "Jordan Lee",
    isActive: true,
    roles: ["manager"],
    createdAt: daysAgo(380),
  },
  {
    id: "user-amelia",
    email: "amelia.brooks@stackveil.io",
    displayName: "Amelia Brooks",
    isActive: true,
    roles: ["developer"],
    createdAt: daysAgo(212),
  },
  {
    id: "user-noah",
    email: "noah.williams@stackveil.io",
    displayName: "Noah Williams",
    isActive: true,
    roles: ["developer"],
    createdAt: daysAgo(126),
  },
  {
    id: "user-priya",
    email: "priya.shah@stackveil.io",
    displayName: "Priya Shah",
    isActive: false,
    roles: ["viewer"],
    createdAt: daysAgo(96),
  },
];

const tasks: TaskItem[] = [
  {
    id: "task-1",
    projectId: projects[0].id,
    projectName: projects[0].name,
    sprintId: null,
    sprintName: "Sprint 09",
    assigneeUserId: "user-amelia",
    assigneeName: "Amelia Brooks",
    createdByUserId: demoUser.id,
    title: "Instrument event pipeline",
    description: "Confirm schema parity before rollout.",
    status: "InProgress",
    priority: "High",
    dueAt: dateOnly(1) + "T17:00:00Z",
    completedAt: null,
    createdAt: daysAgo(6),
  },
  {
    id: "task-2",
    projectId: projects[1].id,
    projectName: projects[1].name,
    sprintId: null,
    sprintName: "Sprint 04",
    assigneeUserId: "user-jordan",
    assigneeName: "Jordan Lee",
    createdByUserId: demoUser.id,
    title: "Review patient intake flow",
    description: "Validate the latest content with clinical ops.",
    status: "Todo",
    priority: "Medium",
    dueAt: dateOnly(3) + "T17:00:00Z",
    completedAt: null,
    createdAt: daysAgo(4),
  },
  {
    id: "task-3",
    projectId: projects[0].id,
    projectName: projects[0].name,
    sprintId: null,
    sprintName: "Sprint 09",
    assigneeUserId: "user-noah",
    assigneeName: "Noah Williams",
    createdByUserId: demoUser.id,
    title: "Publish staging release notes",
    description: null,
    status: "Done",
    priority: "Low",
    dueAt: dateOnly(-1) + "T17:00:00Z",
    completedAt: daysAgo(1),
    createdAt: daysAgo(9),
  },
  {
    id: "task-4",
    projectId: projects[2].id,
    projectName: projects[2].name,
    sprintId: null,
    sprintName: null,
    assigneeUserId: "user-amelia",
    assigneeName: "Amelia Brooks",
    createdByUserId: demoUser.id,
    title: "Confirm import dependencies",
    description: "Waiting on the client data dictionary.",
    status: "Blocked",
    priority: "Urgent",
    dueAt: dateOnly(2) + "T17:00:00Z",
    completedAt: null,
    createdAt: daysAgo(3),
  },
  {
    id: "task-5",
    projectId: projects[1].id,
    projectName: projects[1].name,
    sprintId: null,
    sprintName: "Sprint 04",
    assigneeUserId: "user-noah",
    assigneeName: "Noah Williams",
    createdByUserId: demoUser.id,
    title: "Add consent audit trail",
    description: null,
    status: "InProgress",
    priority: "High",
    dueAt: dateOnly(5) + "T17:00:00Z",
    completedAt: null,
    createdAt: daysAgo(2),
  },
];

const tickets: Ticket[] = [
  {
    id: "ticket-481",
    ticketNumber: 481,
    projectId: projects[0].id,
    projectName: projects[0].name,
    clientId: clients[0].id,
    clientName: clients[0].name,
    subject: "Export report is missing timezone",
    description: "A few exported rows are one day out of range.",
    status: "Open",
    priority: "High",
    assigneeUserId: "user-amelia",
    assigneeName: "Amelia Brooks",
    createdAt: daysAgo(1),
  },
  {
    id: "ticket-480",
    ticketNumber: 480,
    projectId: projects[1].id,
    projectName: projects[1].name,
    clientId: clients[1].id,
    clientName: clients[1].name,
    subject: "Invite link expired too early",
    description: "Review the one-time invite expiration window.",
    status: "InProgress",
    priority: "Medium",
    assigneeUserId: "user-jordan",
    assigneeName: "Jordan Lee",
    createdAt: daysAgo(2),
  },
  {
    id: "ticket-479",
    ticketNumber: 479,
    projectId: projects[0].id,
    projectName: projects[0].name,
    clientId: clients[0].id,
    clientName: clients[0].name,
    subject: "Add saved filters to usage report",
    description: "Request from the analytics team.",
    status: "Resolved",
    priority: "Low",
    assigneeUserId: "user-noah",
    assigneeName: "Noah Williams",
    createdAt: daysAgo(6),
  },
];

const invoices: Invoice[] = [
  {
    id: "invoice-0192",
    clientId: clients[0].id,
    clientName: clients[0].name,
    projectId: projects[0].id,
    projectName: projects[0].name,
    invoiceNumber: "SV-0192",
    status: "Sent",
    currencyCode: "USD",
    subtotal: 18400,
    taxAmount: 0,
    totalAmount: 18400,
    issuedAt: daysAgo(12),
    dueDate: dateOnly(18),
    paidAt: null,
  },
  {
    id: "invoice-0191",
    clientId: clients[1].id,
    clientName: clients[1].name,
    projectId: projects[1].id,
    projectName: projects[1].name,
    invoiceNumber: "SV-0191",
    status: "Overdue",
    currencyCode: "USD",
    subtotal: 12600,
    taxAmount: 0,
    totalAmount: 12600,
    issuedAt: daysAgo(42),
    dueDate: dateOnly(-12),
    paidAt: null,
  },
  {
    id: "invoice-0190",
    clientId: clients[3].id,
    clientName: clients[3].name,
    projectId: projects[2].id,
    projectName: projects[2].name,
    invoiceNumber: "SV-0190",
    status: "Paid",
    currencyCode: "USD",
    subtotal: 9800,
    taxAmount: 0,
    totalAmount: 9800,
    issuedAt: daysAgo(58),
    dueDate: dateOnly(-28),
    paidAt: daysAgo(23),
  },
  {
    id: "invoice-0189",
    clientId: clients[0].id,
    clientName: clients[0].name,
    projectId: projects[0].id,
    projectName: projects[0].name,
    invoiceNumber: "SV-0189",
    status: "Draft",
    currencyCode: "USD",
    subtotal: 7200,
    taxAmount: 0,
    totalAmount: 7200,
    issuedAt: null,
    dueDate: dateOnly(28),
    paidAt: null,
  },
];

const teamMembers: TeamMember[] = [
  { id: "member-1", projectId: projects[0].id, projectName: projects[0].name, userId: demoUser.id, userName: demoUser.displayName, memberRole: "Product lead", joinedAt: daysAgo(75) },
  { id: "member-2", projectId: projects[0].id, projectName: projects[0].name, userId: "user-amelia", userName: "Amelia Brooks", memberRole: "Engineer", joinedAt: daysAgo(72) },
  { id: "member-3", projectId: projects[1].id, projectName: projects[1].name, userId: "user-jordan", userName: "Jordan Lee", memberRole: "Project manager", joinedAt: daysAgo(53) },
  { id: "member-4", projectId: projects[1].id, projectName: projects[1].name, userId: "user-noah", userName: "Noah Williams", memberRole: "Engineer", joinedAt: daysAgo(48) },
];

const sprints: Sprint[] = [
  { id: "sprint-09", projectId: projects[0].id, projectName: projects[0].name, name: "Sprint 09", goal: "Move event ingestion to production.", status: "Active", startDate: dateOnly(-5), endDate: dateOnly(9) },
  { id: "sprint-04", projectId: projects[1].id, projectName: projects[1].name, name: "Sprint 04", goal: "Close consent and accessibility gaps.", status: "Active", startDate: dateOnly(-2), endDate: dateOnly(12) },
  { id: "sprint-03", projectId: projects[1].id, projectName: projects[1].name, name: "Sprint 03", goal: "Ship the first internal pilot.", status: "Completed", startDate: dateOnly(-22), endDate: dateOnly(-8) },
];

const notifications: NotificationItem[] = [
  { id: "notice-1", notificationType: "task.assigned", title: "A task was assigned to you", body: "Instrument event pipeline", actionUrl: "/tasks", readAt: null, createdAt: daysAgo(0) },
  { id: "notice-2", notificationType: "ticket.updated", title: "Ticket status changed", body: "Ticket #480 is now In Progress", actionUrl: "/tickets", readAt: null, createdAt: daysAgo(0) },
  { id: "notice-3", notificationType: "invoice.overdue", title: "Invoice needs attention", body: "SV-0191 is 12 days overdue", actionUrl: "/invoices", readAt: daysAgo(1), createdAt: daysAgo(2) },
];

const auditLogs: AuditLog[] = [
  { id: "audit-1", actorUserId: demoUser.id, actorName: demoUser.displayName, action: "task.status_changed", entityType: "task_item", entityId: "task-3", occurredAt: daysAgo(0), requestId: null, sourceIp: "10.0.4.18", userAgent: "StackVeil Admin" },
  { id: "audit-2", actorUserId: "user-jordan", actorName: "Jordan Lee", action: "ticket.created", entityType: "ticket", entityId: "ticket-481", occurredAt: daysAgo(1), requestId: null, sourceIp: "10.0.4.22", userAgent: "StackVeil Admin" },
  { id: "audit-3", actorUserId: demoUser.id, actorName: demoUser.displayName, action: "invoice.status_changed", entityType: "invoice", entityId: "invoice-0190", occurredAt: daysAgo(2), requestId: null, sourceIp: "10.0.4.18", userAgent: "StackVeil Admin" },
  { id: "audit-4", actorUserId: "user-amelia", actorName: "Amelia Brooks", action: "project.created", entityType: "project", entityId: "project-ledger", occurredAt: daysAgo(3), requestId: null, sourceIp: "10.0.4.31", userAgent: "StackVeil Admin" },
];

const collections: Record<string, unknown[]> = {
  "/clients": clients,
  "/projects": projects,
  "/users": users,
  "/team-members": teamMembers,
  "/sprints": sprints,
  "/tasks": tasks,
  "/tickets": tickets,
  "/invoices": invoices,
  "/notifications": notifications,
  "/audit-logs": auditLogs,
};

export const demoSummary: DashboardSummary = {
  activeProjects: projects.filter((project) => project.status === "Active").length,
  openTasks: tasks.filter((task) => task.status !== "Done").length,
  unresolvedTickets: tickets.filter((ticket) => !["Resolved", "Closed"].includes(ticket.status)).length,
  outstandingInvoices: invoices.filter((invoice) => ["Sent", "Overdue"].includes(invoice.status)).length,
  outstandingByCurrency: [
    {
      currencyCode: "USD",
      amount: invoices
        .filter((invoice) => ["Sent", "Overdue"].includes(invoice.status))
        .reduce((sum, invoice) => sum + invoice.totalAmount, 0),
    },
  ],
  paidByCurrency: [
    {
      currencyCode: "USD",
      amount: invoices
        .filter((invoice) => invoice.status === "Paid")
        .reduce((sum, invoice) => sum + invoice.totalAmount, 0),
    },
  ],
};

export function getDemoPage<T>(path: string, page = 1, pageSize = 100): PageResult<T> {
  const collection = collections[path];
  if (!collection) throw new Error(`Demo data is not configured for ${path}.`);
  const normalizedPage = Math.max(1, page);
  const normalizedSize = Math.min(100, Math.max(1, pageSize));
  const start = (normalizedPage - 1) * normalizedSize;
  return {
    items: collection.slice(start, start + normalizedSize) as T[],
    page: normalizedPage,
    pageSize: normalizedSize,
    totalCount: collection.length,
  };
}

export function createDemoItem<T extends Record<string, unknown>>(
  path: string,
  payload: Record<string, unknown>,
): T {
  const collection = collections[path];
  if (!collection) throw new Error(`Demo data is not configured for ${path}.`);

  const id = `${path.slice(1, -1)}-${crypto.randomUUID()}`;
  const createdAt = new Date().toISOString();
  const common = { id, createdAt };
  let item: Record<string, unknown>;

  switch (path) {
    case "/clients":
      item = { ...common, ...payload };
      break;
    case "/projects":
      item = {
        ...common,
        clientName: null,
        ownerName: demoUser.displayName,
        ...payload,
      };
      break;
    case "/users": {
      const { roleKeys, ...userPayload } = payload;
      item = { ...common, isActive: true, roles: roleKeys ?? ["viewer"], ...userPayload };
      break;
    }
    case "/tasks":
      item = {
        ...common,
        projectName: "New project",
        sprintName: null,
        assigneeName: null,
        createdByUserId: demoUser.id,
        completedAt: null,
        ...payload,
      };
      break;
    case "/tickets":
      item = {
        ...common,
        ticketNumber: 500 + tickets.length,
        projectName: "New project",
        clientName: null,
        assigneeUserId: null,
        assigneeName: null,
        status: "Open",
        ...payload,
      };
      break;
    case "/invoices": {
      const subtotal = Number(payload.subtotal ?? 0);
      const taxAmount = Number(payload.taxAmount ?? 0);
      item = {
        ...common,
        clientName: "New client",
        projectName: null,
        status: "Draft",
        issuedAt: null,
        paidAt: null,
        totalAmount: subtotal + taxAmount,
        ...payload,
      };
      break;
    }
    default:
      throw new Error(`Demo creation is not supported for ${path}.`);
  }

  collection.unshift(item);
  return item as T;
}

export function updateDemoStatus(path: string, id: string, status: string): void {
  const collection = collections[path];
  const item = collection?.find((row) => (row as { id?: string }).id === id) as
    | Record<string, unknown>
    | undefined;
  if (!item) throw new Error(`Demo record ${id} was not found.`);
  item.status = status;
  if (path === "/invoices" && status === "Paid") item.paidAt = new Date().toISOString();
  if (path === "/tasks" && status === "Done") item.completedAt = new Date().toISOString();
}

export function markDemoNotificationRead(id: string): void {
  const item = notifications.find((notification) => notification.id === id);
  if (!item) throw new Error(`Demo notification ${id} was not found.`);
  item.readAt = new Date().toISOString();
}

export function updateDemoUserStatus(id: string, isActive: boolean): void {
  const user = users.find((item) => item.id === id);
  if (!user) throw new Error(`Demo user ${id} was not found.`);
  user.isActive = isActive;
}

export function updateDemoUserRoles(id: string, roleKeys: string[]): void {
  const user = users.find((item) => item.id === id);
  if (!user) throw new Error(`Demo user ${id} was not found.`);
  user.roles = [...roleKeys];
}

