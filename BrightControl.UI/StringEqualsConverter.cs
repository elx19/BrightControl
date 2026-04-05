using System.Globalization;
using System.Windows.Data;

namespace BrightControl.UI;

public class StringEqualsConverter : IValueConverter
{
    public string Target { get; set; } = string.Empty;

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value?.ToString() == Target;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return Binding.DoNothing;
    }
}
