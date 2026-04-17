namespace DesigntechNotificationApp.Shared.Models;

// Bu sınıf senin hem API'deki ayar dosyan, hem de React/MAUI'den gelen JSON paketindir.
public class ConnectionConfig
{
	public LdapConfig Ldap { get; set; } = new();
	public WindchillConfig Windchill { get; set; } = new();
	public PollingConfig Polling { get; set; } = new();
}

public class LdapConfig
{
	public string Server { get; set; } = "";
	public int Port { get; set; } = 389;
	public string BaseDN { get; set; } = "";
	public string UserDN { get; set; } = "";
	public string AdminDN { get; set; } = "";
	public string AdminPassword { get; set; } = "";
}

public class WindchillConfig
{
	public string BaseUrl { get; set; } = "";
	public string WorkItemsEndpoint { get; set; } = "/Windchill/servlet/odata/v5/Workflow/WorkItems";
	public int Timeout { get; set; } = 30;
	public int MaxResults { get; set; } = 50;
	public string CsrfNonce { get; set; } = "";
}

public class PollingConfig
{
	public int IntervalSeconds { get; set; } = 30;
	public bool IsEnabled { get; set; } = true;
	public int MaxConcurrentUsers { get; set; } = 100;
}
// RN'deki o devasa JSON paketinin tam karşılığı
public class SaveConfigRequest
{
	public LdapConfig Ldap { get; set; } = new();
	public WindchillConfig Windchill { get; set; } = new();
	public PollingConfig Polling { get; set; } = new();
}