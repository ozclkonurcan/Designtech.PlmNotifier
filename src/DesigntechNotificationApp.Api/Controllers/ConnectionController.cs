using Microsoft.AspNetCore.Mvc;
using DesigntechNotificationApp.Api.Services;
using DesigntechNotificationApp.Shared.Models;
using DesigntechNotificationApp.Api.Interfaces;

namespace DesigntechNotificationApp.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class ConnectionController : ControllerBase
{
	private readonly ILogger<ConnectionController> _logger;
	private readonly ConfigService _configService;
	private readonly ILdapService _ldapService;
	private readonly IWindchillService _windchillService;

	public ConnectionController(
		ILogger<ConnectionController> logger,
		ConfigService configService,
		ILdapService ldapService,
		IWindchillService windchillService)
	{
		_logger = logger;
		_configService = configService;
		_ldapService = ldapService;
		_windchillService = windchillService;
	}

	// MOBİL UYGULAMANIN AYARLARI KAYDETTİĞİ METOT (Senin hatayı çözen kısım)
	[HttpPost("save-config")]
	public async Task<IActionResult> SaveConfig([FromBody] ConnectionConfig config)
	{
		try
		{
			var success = await _configService.SaveConnectionConfigAsync(config);

			if (success)
			{
				_logger.LogInformation("Yeni ayarlar başarıyla kaydedildi.");
				return Ok(new { success = true, message = "Yapılandırma başarıyla kaydedildi" });
			}

			return BadRequest(new { success = false, message = "Yapılandırma kaydedilemedi" });
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Ayarlar kaydedilirken hata oluştu.");
			return StatusCode(500, new { success = false, message = $"Hata: {ex.Message}" });
		}
	}

	// AYARLARI GERİ OKUMAK İÇİN
	[HttpGet("get-config")]
	public IActionResult GetConfig()
	{
		try
		{
			var config = _configService.GetConnectionConfig() ?? new ConnectionConfig();
			return Ok(new { success = true, config = config });
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Ayarlar okunamadı.");
			return StatusCode(500, new { success = false, message = "Ayarlar okunamadı." });
		}
	}

	// --- TEST UÇ NOKTALARI (Sihirbazda test butonları varsa diye) ---

	[HttpPost("test-ldap")]
	public async Task<IActionResult> TestLdap([FromBody] LdapConfig config)
	{
		var result = await _ldapService.TestConnectionAsync(config);
		return result ? Ok(new { success = true, message = "LDAP Başarılı" })
					  : BadRequest(new { success = false, message = "LDAP Başarısız" });
	}

	[HttpPost("test-windchill")]
	public async Task<IActionResult> TestWindchill([FromBody] WindchillTestRequest request)
	{
		var result = await _windchillService.TestConnectionAsync(request.Username, request.Password);
		return result ? Ok(new { success = true, message = "Windchill Başarılı" })
					  : BadRequest(new { success = false, message = "Windchill Başarısız" });
	}
}

// Sadece test uç noktası için küçük bir DTO
public class WindchillTestRequest
{
	public string Username { get; set; } = string.Empty;
	public string Password { get; set; } = string.Empty;
}