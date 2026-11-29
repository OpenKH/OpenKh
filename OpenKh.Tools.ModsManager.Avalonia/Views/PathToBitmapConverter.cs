using Avalonia.Data.Converters;
using Avalonia.Media.Imaging;
using System;
using System.Globalization;
using System.IO;

namespace OpenKh.Tools.ModsManager.Avalonia.Views
{
    /// <summary>A file path to an image; nothing for a missing file (the Windows app's placeholder icon is an empty file).</summary>
    public sealed class PathToBitmapConverter : IValueConverter
    {
        public static readonly PathToBitmapConverter Instance = new();

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                if (value is string path && File.Exists(path))
                    return new Bitmap(path);
            }
            catch (Exception)
            {
                // A broken image shows nothing, as in the Windows app.
            }
            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
