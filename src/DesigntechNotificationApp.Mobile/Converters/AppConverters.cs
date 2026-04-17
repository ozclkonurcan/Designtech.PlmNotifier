using System.Globalization;

namespace DesigntechNotificationApp.Mobile.Converters;

// True gelirse False, False gelirse True yapar (Loading varken butonu gizlemek için)
public class InverseBoolConverter : IValueConverter
{
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		=> value is bool b && !b;

	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		=> value;
}

// Metin doluysa True, boşsa False döner (Hata mesajı varsa Label'ı göstermek için)
public class StringHasValueConverter : IValueConverter
{
	public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
		=> !string.IsNullOrWhiteSpace(value as string);

	public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
		=> value;
}