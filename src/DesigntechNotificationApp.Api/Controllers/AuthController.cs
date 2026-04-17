using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using DesigntechNotificationApp.Api.Interfaces;
using DesigntechNotificationApp.Api.Services;
using DesigntechNotificationApp.Shared.Models;
	
namespace DesigntechNotificationApp.Api.Controllers;
 
[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
	private readonly ILogger<AuthController> _logger;
	private readonly IConfiguration _configuration;
	private readonly ConfigService _configService;
	private readonly IWindchillService _windchillService;
	private readonly ILdapService _ldapService;

	// Not: Bu servisleri de bir sonraki adımda temizleyeceğiz, şimdilik eski halleriyle çağırıyoruz
	private readonly NotificationService _notificationService;
	private readonly UserSessionService _userSessionService;

	public AuthController(
		ILogger<AuthController> logger,
		IConfiguration configuration,
		ConfigService configService,
		IWindchillService windchillService,
		ILdapService ldapService,
		NotificationService notificationService,
		UserSessionService userSessionService)
	{
		_logger = logger;
		_configuration = configuration;
		_configService = configService;
		_windchillService = windchillService;
		_ldapService = ldapService;
		_notificationService = notificationService;
		_userSessionService = userSessionService;
	}

	[HttpGet("validate")]
	[Authorize] // Sadece geçerli JWT token'ı olanlar girebilir
	public IActionResult ValidateToken()
	{
		var username = User.FindFirst(ClaimTypes.Name)?.Value;
		return Ok(new { success = true, username = username, message = "Token geçerli." });
	}

	[HttpPost("login")]
	public async Task<IActionResult> Login([FromBody] LoginRequest loginRequest)
	{
		try
		{
			_logger.LogInformation($"Giriş denemesi: {loginRequest.Username}");

			// 1. Ayarları Getir
			var config = _configService.GetConnectionConfig();
			if (config?.Ldap == null || string.IsNullOrEmpty(config.Ldap.Server))
				return BadRequest(new LoginResponse { Success = false, Message = "LDAP yapılandırması bulunamadı." });

			if (config?.Windchill == null || string.IsNullOrEmpty(config.Windchill.BaseUrl))
				return BadRequest(new LoginResponse { Success = false, Message = "Windchill yapılandırması bulunamadı." });

			// 2. LDAP Doğrulaması (İşçiye devrettik)
			var ldapResult = await _ldapService.AuthenticateAsync(loginRequest.Username, loginRequest.Password, config.Ldap);
			if (!ldapResult.Success)
			{
				_logger.LogWarning($"LDAP başarısız: {loginRequest.Username}");
				return Unauthorized(new LoginResponse { Success = false, Message = ldapResult.Message });
			}

			// 3. Windchill Erişimi (İşçiye devrettik)
			var windchillTest = await _windchillService.TestConnectionAsync(loginRequest.Username, loginRequest.Password);
			if (!windchillTest)
			{
				_logger.LogWarning($"Windchill erişimi reddedildi: {loginRequest.Username}");
				return Unauthorized(new LoginResponse { Success = false, Message = "Windchill API'sine erişim reddedildi." });
			}

			// 4. Token Üretimi
			var token = GenerateJwtToken(loginRequest.Username);

			// 5. Arka Plan Servislerine Kayıt
			HttpContext.Session.SetString("Username", loginRequest.Username);
			await _userSessionService.AddUserSessionAsync(loginRequest.Username, "API_LOGIN");
			await _notificationService.RegisterUserCredentials(loginRequest.Username, loginRequest.Password);

			_logger.LogInformation($"Giriş başarılı: {loginRequest.Username}");

			// 6. Temiz DTO Modelimizi Dönüyoruz
			return Ok(new LoginResponse
			{
				Success = true,
				Message = "Giriş başarılı",
				Token = token,
				User = new UserDto
				{
					Username = loginRequest.Username,
					LoginTime = DateTime.Now,
					HasWindchillAccess = true
				}
			});
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, $"Login hatası: {loginRequest.Username}");
			return StatusCode(500, new LoginResponse { Success = false, Message = "Giriş işlemi sırasında sunucu hatası oluştu." });
		}
	}

	[HttpPost("logout")]
	public async Task<IActionResult> Logout()
	{
		try
		{
			// İşi sağlama alıyoruz: Önce Token'dan, yoksa Session'dan username'i bul
			var username = User.FindFirst(ClaimTypes.Name)?.Value ?? HttpContext.Session.GetString("Username");

			if (!string.IsNullOrEmpty(username))
			{
				await _notificationService.RemoveUserCredentials(username);
				await _userSessionService.RemoveUserSessionAsync(username, "API_LOGIN");
				HttpContext.Session.Clear();

				_logger.LogInformation($"Kullanıcı çıkış yaptı: {username}");
			}

			return Ok(new { success = true, message = "Çıkış başarılı" });
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Logout hatası");
			return StatusCode(500, new { success = false, message = "Çıkış işlemi sırasında hata oluştu" });
		}
	}

	// Yardımcı Metod: JWT Token Üretici
	private string GenerateJwtToken(string userName)
	{
		var jwtKey = _configuration.GetValue<string>("JwtSettings:Key") ?? "SuperSecretKeyForJwtGeneration123456789012345678901234567890";
		var jwtIssuer = _configuration.GetValue<string>("JwtSettings:Issuer") ?? "DesigntechNotificationApi";
		var jwtAudience = _configuration.GetValue<string>("JwtSettings:Audience") ?? "DesigntechClients";

		var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey));
		var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

		var claims = new[]
		{
			new Claim(ClaimTypes.Name, userName),
			new Claim(ClaimTypes.NameIdentifier, userName),
			new Claim("username", userName)
		};

		var token = new JwtSecurityToken(
			issuer: jwtIssuer,
			audience: jwtAudience,
			claims: claims,
			expires: DateTime.Now.AddHours(8),
			signingCredentials: credentials
		);

		return new JwtSecurityTokenHandler().WriteToken(token);
	}
}