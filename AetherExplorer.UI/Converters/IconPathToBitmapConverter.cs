using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using AetherExplorer.Core.Interfaces;
using SkiaSharp;
using System.Globalization;
using System.Text.RegularExpressions;
namespace AetherExplorer.UI.Converters;
public class IconPathToBitmapConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string path || string.IsNullOrEmpty(path))
            return null;
        try
        {
            if (!File.Exists(path))
                return null;
            if (path.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
            {
                var isSymbolic = path.Contains("symbolic", StringComparison.OrdinalIgnoreCase)
                    || Path.GetFileNameWithoutExtension(path).EndsWith("-symbolic", StringComparison.OrdinalIgnoreCase);
                return isSymbolic ? LoadSymbolicSvgAsBitmap(path) : LoadSvgAsBitmap(path);
            }
            using var stream = File.OpenRead(path);
            return new Bitmap(stream);
        }
        catch
        {
            return null;
        }
    }
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => Avalonia.AvaloniaProperty.UnsetValue;
    private static Bitmap? LoadSvgAsBitmap(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            var svg = new SkiaSharp.Extended.Svg.SKSvg();
            svg.Load(stream);
            var (width, height) = svg.CanvasSize.Width > 0 && svg.CanvasSize.Height > 0
                ? ((int)svg.CanvasSize.Width, (int)svg.CanvasSize.Height)
                : (16, 16);
            using var bitmap = new SKBitmap(width, height);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);
            if (svg.Picture != null)
                canvas.DrawPicture(svg.Picture);
            canvas.Flush();
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            using var memStream = new MemoryStream(data.ToArray());
            return new Bitmap(memStream);
        }
        catch
        {
            return null;
        }
    }
    private static Bitmap? LoadSymbolicSvgAsBitmap(string path)
    {
        try
        {
            var themeColor = GetSymbolicIconColor();
            var svgContent = File.ReadAllText(path);
            var recoloredSvg = RecolorSvg(svgContent, themeColor);
            var svg = new SkiaSharp.Extended.Svg.SKSvg();
            svg.Load(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(recoloredSvg)));
            var (width, height) = svg.CanvasSize.Width > 0 && svg.CanvasSize.Height > 0
                ? ((int)svg.CanvasSize.Width, (int)svg.CanvasSize.Height)
                : (16, 16);
            using var bitmap = new SKBitmap(width, height);
            using var canvas = new SKCanvas(bitmap);
            canvas.Clear(SKColors.Transparent);
            if (svg.Picture != null)
                canvas.DrawPicture(svg.Picture);
            canvas.Flush();
            using var image = SKImage.FromBitmap(bitmap);
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            using var memStream = new MemoryStream(data.ToArray());
            return new Bitmap(memStream);
        }
        catch
        {
            return null;
        }
    }
    private static string RecolorSvg(string svgContent, string color)
    {
        svgContent = Regex.Replace(svgContent, @"fill\s*=\s*""(?:(?!none)[^""])*""", $"fill=\"{color}\"", RegexOptions.IgnoreCase);
        svgContent = Regex.Replace(svgContent, @"stroke\s*=\s*""(?:(?!none)[^""])*""", $"stroke=\"{color}\"", RegexOptions.IgnoreCase);
        svgContent = Regex.Replace(svgContent, @"style\s*=\s*""([^""]*)fill\s*:\s*([^;""]*)""", $"style=\"$1fill:{color}\"", RegexOptions.IgnoreCase);
        svgContent = Regex.Replace(svgContent, @"style\s*=\s*""([^""]*)stroke\s*:\s*([^;""]*)""", $"style=\"$1stroke:{color}\"", RegexOptions.IgnoreCase);
        svgContent = Regex.Replace(svgContent, @"color\s*=\s*""[^""]*""", $"color=\"{color}\"", RegexOptions.IgnoreCase);
        return svgContent;
    }
    private static string GetSymbolicIconColor()
    {
        try
        {
            if (App.Services?.GetService(typeof(IThemeService)) is IThemeService themeService)
                return themeService.IsDarkMode ? "#FFFFFF" : "#000000";
        }
        catch { }
        return "#FFFFFF";
    }
}
