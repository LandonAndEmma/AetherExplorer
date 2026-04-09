using System;
using System.Globalization;
using AetherExplorer.Core.Models;
using Avalonia.Data.Converters;

namespace AetherExplorer.UI.Converters
{
    public class NavigationItemToPathConverter : IValueConverter
    {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is NavigationItem navItem)
            {
                // Return path only for bookmark and drive items, not for sections
                return navItem.Type == NavigationItemType.Bookmark || navItem.Type == NavigationItemType.Drive
                    ? navItem.Path
                    : null;
            }
            return null;
        }

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
