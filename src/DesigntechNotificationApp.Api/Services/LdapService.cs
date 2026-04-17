using System.DirectoryServices.Protocols;
using System.Net;
using DesigntechNotificationApp.Api.Interfaces;
using DesigntechNotificationApp.Shared.Models;

namespace DesigntechNotificationApp.Api.Services;

public class LdapService : ILdapService
{
	private readonly ILogger<LdapService> _logger;

	public LdapService(ILogger<LdapService> logger)
	{
		_logger = logger;
	}

	public async Task<LdapAuthResult> AuthenticateAsync(string username, string password, LdapConfig config)
	{
		return await Task.Run(() =>
		{
			try
			{
				using var connection = new LdapConnection($"{config.Server}:{config.Port}");
				connection.Timeout = TimeSpan.FromSeconds(15);

				// 1. Admin/Service Account ile Bağlan (Arama yapabilmek için)
				connection.Credential = new NetworkCredential(config.AdminDN, config.AdminPassword);
				connection.AuthType = AuthType.Basic;
				connection.Bind();

				// 2. Kullanıcının Gerçek Kimliğini (DN) Bul
				var userDN = SearchUserDN(connection, username, config);
				if (string.IsNullOrEmpty(userDN))
				{
					return new LdapAuthResult { Success = false, Message = "Kullanıcı Active Directory'de bulunamadı." };
				}

				// 3. Kullanıcının Kendisi Olarak Bağlanmayı Dene (Şifre Kontrolü)
				using var userConnection = new LdapConnection($"{config.Server}:{config.Port}");
				userConnection.Timeout = TimeSpan.FromSeconds(10);
				userConnection.Credential = new NetworkCredential(userDN, password);
				userConnection.AuthType = AuthType.Basic;

				userConnection.Bind(); // Eğer şifre yanlışsa burada LdapException fırlatır

				return new LdapAuthResult { Success = true, Message = "Giriş başarılı." };
			}
			catch (LdapException ex)
			{
				_logger.LogWarning($"LDAP Şifre/Bağlantı Hatası: {ex.Message}");
				return new LdapAuthResult { Success = false, Message = "Kullanıcı adı veya şifre hatalı." };
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "LDAP Beklenmeyen Hata");
				return new LdapAuthResult { Success = false, Message = "Sunucuya bağlanılamadı." };
			}
		});
	}

	public Task<bool> TestConnectionAsync(LdapConfig config)
	{
		try
		{
			using var connection = new LdapConnection($"{config.Server}:{config.Port}");
			connection.Timeout = TimeSpan.FromSeconds(10);

			if (!string.IsNullOrEmpty(config.AdminDN))
			{
				connection.Credential = new NetworkCredential(config.AdminDN, config.AdminPassword);
			}

			connection.AuthType = AuthType.Basic;
			connection.Bind();
			return Task.FromResult(true);
		}
		catch
		{
			return Task.FromResult(false);
		}
	}

	private string? SearchUserDN(LdapConnection connection, string username, LdapConfig config)
	{
		try
		{
			// Hem Windows (sAMAccountName) hem Linux (uid) sistemleri için arama filtresi
			var searchFilters = new[] { $"(sAMAccountName={username})", $"(userPrincipalName={username})", $"(cn={username})", $"(uid={username})" };
			var searchBase = !string.IsNullOrEmpty(config.UserDN) ? config.UserDN : config.BaseDN;

			foreach (var filter in searchFilters)
			{
				var searchRequest = new SearchRequest(searchBase, filter, SearchScope.Subtree, new[] { "distinguishedName" });
				try
				{
					var response = (SearchResponse)connection.SendRequest(searchRequest);
					if (response.Entries.Count > 0)
						return response.Entries[0].DistinguishedName;
				}
				catch { continue; }
			}
			return null;
		}
		catch
		{
			return null;
		}
	}
}