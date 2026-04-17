using DesigntechNotificationApp.Shared.Models;

namespace DesigntechNotificationApp.Api.Interfaces
{
	public interface IWindchillService
	{
		// Kullanıcının iş emirlerini çeker
		Task<List<WindchillWorkItem>> GetUserWorkItemsAsync(string username, string password);

		// Kullanıcının Windchill API'ye erişimi var mı diye test eder
		Task<bool> TestConnectionAsync(string username, string password);
	}
}
