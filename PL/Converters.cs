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

/// <summary>
/// Converts ButtonText to IsEnabled boolean.
/// Returns false if ButtonText contains "Update", true otherwise.
/// Used to disable controls in Update mode.
/// </summary>
public class StatusToIsEnabledConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string buttonText)
        {
            // Example logic: enable if status is "Active"
            if (buttonText.Contains("Update"))
            {
                return false;
            }      
        }
        return true;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException("ConvertBack is not supported for StatusToIsEnabledConverter");
    }
}

public class StatusToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        // Example logic: visible if value is true, collapsed otherwise
        if (value is bool boolValue)
            return boolValue ? Visibility.Visible : Visibility.Collapsed;

        // Adjust logic as needed for your status type
        return Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}

/// <summary>
/// Converts null value to Visibility.
/// Returns Collapsed if value is null, Visible otherwise.
/// Used to show/hide UI elements based on whether data exists.
/// </summary>
public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        // If value is null, collapse the element
        if (value == null)
        {
            return Visibility.Collapsed;
        }
        
        // If value exists, make the element visible
        return Visibility.Visible;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException("ConvertBack is not supported for NullToVisibilityConverter");
    }
}

public class BoolToStartStopTextConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var running = value is bool b && b;
        return running ? "? Stop Simulator" : "? Start Simulator";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        // optional: allow binding back from text, not needed
        throw new NotImplementedException();
    }
}

public class InverseBooleanConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b)
            return !b;
        return true;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is bool b)
            return !b;
        return false;
    }
}