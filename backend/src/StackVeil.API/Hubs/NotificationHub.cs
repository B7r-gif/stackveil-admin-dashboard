using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace StackVeil.API.Hubs;

[Authorize]
public sealed class NotificationHub : Hub
{
}
