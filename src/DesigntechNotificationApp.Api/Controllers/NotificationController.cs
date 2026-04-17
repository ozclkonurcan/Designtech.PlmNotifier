using DesigntechNotificationApp.Api.Hubs;
using DesigntechNotificationApp.Api.Services;
using DesigntechNotificationApp.Shared.Models;
namespace DesigntechNotificationApp.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using System.Security.Claims;


[Route("api/[controller]")]
[ApiController]
[Authorize]
public class NotificationController : ControllerBase
{
	private readonly ILogger<NotificationController> _logger;
	private readonly UserSessionService _userSessionService;
	private readonly UserDataService _userDataService;
	private readonly FcmPushService _fcmPushService;
	private readonly IHubContext<NotificationHub> _hubContext;

	public NotificationController(
		ILogger<NotificationController> logger,
		UserSessionService userSessionService,
		UserDataService userDataService,
		IHubContext<NotificationHub> hubContext,
		FcmPushService fcmPushService)
	{
		_logger = logger;
		_userSessionService = userSessionService;
		_userDataService = userDataService;
		_hubContext = hubContext;
		_fcmPushService = fcmPushService;
	}

	[HttpGet("workitems")]
	public async Task<IActionResult> GetWorkItems()
	{
		try
		{
			var username = User.FindFirst(ClaimTypes.Name)?.Value;
			if (string.IsNullOrEmpty(username))
				return Unauthorized(new WorkItemsResponse { Success = false, Error = "Kullanıcı bilgisi bulunamadı" });

			// Ham veriyi alıyoruz
			var rawWorkItems = await _userDataService.GetUserLastWorkItemsAsync(username);

			// Ham veriyi DTO'ya (Mobilin beklediği temiz formata) çeviriyoruz (Mapping)
			var dtoWorkItems = rawWorkItems.Select(w => new WorkItemDto
			{
				Id = w.Id,
				TaskName = w.TaskName,
				CreatedOn = w.CreatedOn,
				State = w.State,
				Priority = w.Priority,
				Subject = new WorkItemSubject { SubjectName = w.Subject?.SubjectName ?? "" },
				Activity = new WorkItemActivity { Name = w.Activity?.Name ?? "" }
			}).ToList();

			// Sizin Shared projesindeki WorkItemsResponse ile tam uyumlu döndürüyoruz!
			return Ok(new WorkItemsResponse
			{
				Success = true,
				Data = dtoWorkItems,
				Count = dtoWorkItems.Count,
				Username = username
			});
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "İş emirleri alınırken hata oluştu.");
			return StatusCode(500, new WorkItemsResponse { Success = false, Error = "Veriler alınamadı" });
		}
	}
}