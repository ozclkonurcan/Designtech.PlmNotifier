using System.Globalization;

namespace DesigntechNotificationApp.Mobile.Converters;

public class PriorityColorConverter : IValueConverter
{
	public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		var priority = value?.ToString()?.ToLower() ?? "";

		return priority switch
		{
			"highest" => Color.FromArgb("#dc3545"), // Kırmızı
			"high" => Color.FromArgb("#fd7e14"),    // Turuncu
			"medium" => Color.FromArgb("#ffc107"),  // Sarı
			"low" => Color.FromArgb("#28a745"),     // Yeşil
			_ => Color.FromArgb("#6c757d")          // Gri
		};
	}

	public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
	{
		throw new NotImplementedException();
	}
}