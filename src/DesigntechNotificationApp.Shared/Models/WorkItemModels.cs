using System.Text.Json.Serialization;

namespace DesigntechNotificationApp.Shared.Models;

// --- MOBİL UYGULAMANIN BEKLEDİĞİ TEMİZ VERİLER (DTO) ---
public class WorkItemSubject
{
	public string Id { get; set; } = string.Empty;
	public string SubjectName { get; set; } = string.Empty;
	public string Number { get; set; } = string.Empty;
}

public class WorkItemActivity
{
	public string Id { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string Description { get; set; } = string.Empty;
}

public class WorkItemDto
{
	public string Id { get; set; } = string.Empty;
	public string TaskName { get; set; } = string.Empty;
	public DateTime CreatedOn { get; set; }
	public string State { get; set; } = string.Empty;
	public string Priority { get; set; } = string.Empty;

	public WorkItemSubject Subject { get; set; } = new();
	public WorkItemActivity Activity { get; set; } = new();
}

public class WorkItemsResponse
{
	[JsonPropertyName("success")]
	public bool Success { get; set; }

	[JsonPropertyName("data")]
	public List<WorkItemDto> Data { get; set; } = new();

	public int Count { get; set; }
	public string? Username { get; set; }
	public string? Error { get; set; }
}

// --- API'NİN WINDCHILL'DEN ÇEKTİĞİ HAM VERİLER ---
public class WindchillWorkItem
{
	public string Id { get; set; } = "";
	public string TaskName { get; set; } = "";
	public DateTime CreatedOn { get; set; }
	public string State { get; set; } = "";
	public string Priority { get; set; } = "";
	public WindchillSubject? Subject { get; set; }
	public WindchillActivity? Activity { get; set; }
}

public class WindchillSubject
{
	public string Id { get; set; } = "";
	public string SubjectName { get; set; } = "";
	public string Number { get; set; } = "";
}

public class WindchillActivity
{
	public string Id { get; set; } = "";
	public string Name { get; set; } = "";
	public string Description { get; set; } = "";
}

public class WindchillApiResponse
{
	public List<WindchillWorkItem> Value { get; set; } = new();
	public int Count { get; set; }
	public string? NextLink { get; set; }
}


// --- BİLDİRİM VE VERİ KARŞILAŞTIRMA MODELLERİ ---
public class UserNotificationData
{
	public string Username { get; set; } = "";
	public List<WindchillWorkItem> LastWorkItems { get; set; } = new();
	public DateTime LastCheck { get; set; }
	public string DataFilePath { get; set; } = "";
}

public class NotificationMessage
{
	public string Type { get; set; } = ""; // NEW_WORKITEM, UPDATE_WORKITEM
	public List<WindchillWorkItem> NewItems { get; set; } = new();
	public List<WindchillWorkItem> UpdatedItems { get; set; } = new();
	public DateTime Timestamp { get; set; } = DateTime.Now;
	public int TotalCount { get; set; }
}