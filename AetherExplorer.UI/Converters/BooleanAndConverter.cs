using System;
using System.Globalization;
using Avalonia.Data.Converters;
namespace AetherExplorer.UI.Converters
{
    public class BooleanAndConverter : IMultiValueConverter
    {
        public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
        {
            if (values.Count >= 2)
            {
                bool value1 = values[0] is bool bool1 && bool1;
                bool value2 = values[1] is bool bool2 && bool2;
                return value1 && value2;
            }
            return false;
        }
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
            => Avalonia.AvaloniaProperty.UnsetValue;
    }
}
