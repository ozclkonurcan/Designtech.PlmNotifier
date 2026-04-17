using DesigntechNotificationApp.Shared.Models;

namespace DesigntechNotificationApp.Api.Interfaces
{
	public interface ILdapService
	{
		// LDAP'a bağlanıp kullanıcıyı doğrular
		Task<LdapAuthResult> AuthenticateAsync(string username, string password, LdapConfig config);

		// Sadece sunucuya bağlanabiliyor muyuz diye test eder
		Task<bool> TestConnectionAsync(LdapConfig config);
	}
}
