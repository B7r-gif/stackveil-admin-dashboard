namespace StackVeil.Domain.Common;

public static class RoleKeys
{
    public const string Admin = "admin";
    public const string Manager = "manager";
    public const string Developer = "developer";
    public const string Viewer = "viewer";

    public static readonly string[] All = [Admin, Manager, Developer, Viewer];
}

public static class PermissionKeys
{
    public const string DashboardRead = "dashboard.read";
    public const string UsersRead = "users.read";
    public const string UsersManage = "users.manage";
    public const string ProjectsRead = "projects.read";
    public const string ProjectsManage = "projects.manage";
    public const string ClientsRead = "clients.read";
    public const string ClientsManage = "clients.manage";
    public const string TasksRead = "tasks.read";
    public const string TasksManage = "tasks.manage";
    public const string TicketsRead = "tickets.read";
    public const string TicketsManage = "tickets.manage";
    public const string InvoicesRead = "invoices.read";
    public const string InvoicesManage = "invoices.manage";
    public const string AuditRead = "audit.read";
}
