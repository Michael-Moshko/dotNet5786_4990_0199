using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace PL;

/// <summary>
/// Converts ButtonText to IsReadOnly boolean.
/// Returns true if ButtonText contains "Update", false otherwise.
/// Used to lock ID field in Update mode.
/// </summary>
public class StatusToReadOnlyConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string buttonText)
        {
            // If ButtonText contains "Update", field should be read-only
            return buttonText.Contains("Update");
        }
        return false; // Default to editable
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException("ConvertBack is not supported for StatusToReadOnlyConverter");
    }
}

/// <summary>
/// Converts ButtonText to Background color.
/// Returns gray background for Update mode (read-only), white for Add mode.
/// </summary>
public class StatusToBackgroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string buttonText && buttonText.Contains("Update"))
        {
            // Read-only background (gray)
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F3F3F3"));
        }
        // Editable background (white)
        return new SolidColorBrush(Colors.White);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException("ConvertBack is not supported for StatusToBackgroundConverter");
    }
}

/// <summary>
/// Converts ButtonText to Foreground color.
/// Returns gray text for Update mode (read-only), dark for Add mode.
/// </summary>
public class StatusToForegroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string buttonText && buttonText.Contains("Update"))
        {
            // Read-only text color (gray)
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#666666"));
        }
        // Editable text color (dark)
        return new SolidColorBrush(Colors.Black);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException("ConvertBack is not supported for StatusToForegroundConverter");
    }
}

/// <summary>
/// Converts ButtonText to Cursor type.
/// Returns Arrow cursor for Update mode (read-only), IBeam for Add mode.
/// </summary>
public class StatusToCursorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string buttonText && buttonText.Contains("Update"))
        {
            // Read-only cursor (Arrow)
            return System.Windows.Input.Cursors.Arrow;
        }
        // Editable cursor (IBeam)
        return System.Windows.Input.Cursors.IBeam;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException("ConvertBack is not supported for StatusToCursorConverter");
    }
}