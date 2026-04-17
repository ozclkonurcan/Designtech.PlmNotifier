using DesigntechNotificationApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace DesigntechNotificationApp.Api.Hubs;

[Authorize]
public class NotificationHub : Hub
{
	private readonly ILogger<NotificationHub> _logger;
	private readonly UserSessionService _userSessionService;

	public NotificationHub(ILogger<NotificationHub> logger, UserSessionService userSessionService)
	{
		_logger = logger;
		_userSessionService = userSessionService;
	}

	public override async Task OnConnectedAsync()
	{
		var username = Context.User?.Identity?.Name;
		if (!string.IsNullOrEmpty(username))
		{
			await _userSessionService.AddUserSessionAsync(username, Context.ConnectionId);
			await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{username}");

			_logger.LogInformation($"Kullanıcı {username} SignalR'a bağlandı. ID: {Context.ConnectionId}");

			await Clients.Caller.SendAsync("Connected", new { message = "SignalR bağlantısı başarılı" });
		}
		await base.OnConnectedAsync();
	}

	public override async Task OnDisconnectedAsync(Exception? exception)
	{
		var username = Context.User?.Identity?.Name;
		if (!string.IsNullOrEmpty(username))
		{
			await _userSessionService.RemoveUserSessionAsync(username, Context.ConnectionId);
			await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"User_{username}");
		}
		await base.OnDisconnectedAsync(exception);
	}
}