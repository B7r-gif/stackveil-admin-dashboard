export type ClientStatus = "Active" | "Inactive" | "Prospect";
export type ProjectStatus = "Planned" | "Active" | "OnHold" | "Completed" | "Cancelled";
export type TaskStatus = "Todo" | "InProgress" | "Blocked" | "Done";
export type Priority = "Low" | "Medium" | "High" | "Urgent";
export type TicketStatus = "New" | "Open" | "InProgress" | "Resolved" | "Closed";
export type InvoiceStatus = "Draft" | "Sent" | "Paid" | "Overdue" | "Void";

export interface AuthUser {
  id: string;
  email: string;
  displayName: string;
  roles: string[];
  permissions: string[];
}

export interface AuthResponse {
  accessToken: string;
  accessTokenExpiresAt: string;
  user: AuthUser;
}

export interface PageResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
}

export interface CurrencyAmount {
  currencyCode: string;
  amount: number;
}

export interface DashboardSummary {
  activeProjects: number;
  openTasks: number;
  unresolvedTickets: number;
  outstandingInvoices: number;
  outstandingByCurrency: CurrencyAmount[];
  paidByCurrency: CurrencyAmount[];
}

export interface Client {
  id: string;
  name: string;
  companyName: string | null;
  primaryContactName: string | null;
  primaryContactEmail: string | null;
  phone: string | null;
  status: ClientStatus;
  createdAt: string;
}

export interface Project {
  id: string;
  clientId: string | null;
  clientName: string | null;
  ownerUserId: string;
  ownerName: string;
  projectCode: string;
  name: string;
  description: string | null;
  status: ProjectStatus;
  startDate: string | null;
  targetEndDate: string | null;
  createdAt: string;
}

export interface ManagedUser {
  id: string;
  email: string;
  displayName: string;
  isActive: boolean;
  roles: string[];
  createdAt: string;
}

export interface TeamMember {
  id: string;
  projectId: string;
  projectName: string;
  userId: string;
  userName: string;
  memberRole: string;
  joinedAt: string;
}

export interface Sprint {
  id: string;
  projectId: string;
  projectName: string;
  name: string;
  goal: string | null;
  status: "Planned" | "Active" | "Completed";
  startDate: string;
  endDate: string;
}

export interface TaskItem {
  id: string;
  projectId: string;
  projectName: string;
  sprintId: string | null;
  sprintName: string | null;
  assigneeUserId: string | null;
  assigneeName: string | null;
  createdByUserId: string;
  title: string;
  description: string | null;
  status: TaskStatus;
  priority: Priority;
  dueAt: string | null;
  completedAt: string | null;
  createdAt: string;
}

export interface Ticket {
  id: string;
  ticketNumber: number;
  projectId: string;
  projectName: string;
  clientId: string | null;
  clientName: string | null;
  subject: string;
  description: string;
  status: TicketStatus;
  priority: Priority;
  assigneeUserId: string | null;
  assigneeName: string | null;
  createdAt: string;
}

export interface Invoice {
  id: string;
  clientId: string;
  clientName: string;
  projectId: string | null;
  projectName: string | null;
  invoiceNumber: string;
  status: InvoiceStatus;
  currencyCode: string;
  subtotal: number;
  taxAmount: number;
  totalAmount: number;
  issuedAt: string | null;
  dueDate: string | null;
  paidAt: string | null;
}

export interface NotificationItem {
  id: string;
  notificationType: string;
  title: string;
  body: string;
  actionUrl: string | null;
  readAt: string | null;
  createdAt: string;
}

export interface AuditLog {
  id: string;
  actorUserId: string | null;
  actorName: string | null;
  action: string;
  entityType: string;
  entityId: string | null;
  occurredAt: string;
  requestId: string | null;
  sourceIp: string | null;
  userAgent: string | null;
}
