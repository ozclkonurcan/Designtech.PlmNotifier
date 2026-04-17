namespace DesigntechNotificationApp.Shared.Models;

// --- MOBİL UYGULAMANIN KULLANDIKLARI (DTO) ---
public class LoginRequest
{
	public string Username { get; set; } = string.Empty;
	public string Password { get; set; } = string.Empty;
}

public class LoginResponse
{
	public bool Success { get; set; }
	public string? Message { get; set; }
	public string? Token { get; set; }
	public UserDto? User { get; set; }
}

public class UserDto
{
	public string Username { get; set; } = string.Empty;
	public DateTime LoginTime { get; set; }
	public bool HasWindchillAccess { get; set; }
}

// --- API'NİN ARKA PLANDA KULLANDIKLARI ---
public class LdapAuthResult
{
	public bool Success { get; set; }
	public string Message { get; set; } = "";
}