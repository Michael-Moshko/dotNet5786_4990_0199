using System;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows;

namespace PL;

/// <summary>
/// Centralized helper for user-facing dialogs.
///
/// Goals:
/// - Keep UI messages consistent across windows.
/// - Avoid leaking technical details (stack traces, internal types) to end users.
/// - Provide small mapping layer from BL exceptions to actionable guidance.
///
/// NOTE: This is a simple helper (not a logging framework).
/// Technical details are written to Debug output only.
/// </summary>
internal static class UiMessages
{
    internal static void Info(string message, string title = "Information")
    => MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);

    internal static void Warning(string message, string title = "Warning")
    => MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);

    internal static void Error(string message, string title = "Error")
    => MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);

    internal static bool Confirm(string message, string title = "Please confirm")
    => MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;

    /// <summary>
    /// Shows a friendly error to the user and logs the technical details to Debug output.
    /// This helps developers diagnose issues without exposing internal exceptions to users.
    /// </summary>
    internal static void Error(Exception ex, string userMessage, string title = "Error")
    {
        Debug.WriteLine($"[UI ERROR] {title}: {userMessage}");
        Debug.WriteLine(ex);
        Error(userMessage, title);
    }

    /// <summary>
    /// Converts known BL exceptions/messages into clear, user-friendly guidance.
    ///
    /// Guidance:
    /// - Prefer mapping by exception type (stable) over parsing message text.
    /// - Use message parsing only as a fallback for mixed legacy exceptions.
    /// </summary>
    internal static string ToUserMessage(Exception ex)
    {
        // Prefer mapping by exception type (strongest and most stable signal).
        if (ex is BO.BlBadAddress)
            return "We couldn't recognize the address. Please check the address (street, number, city) and try again.";

        if (ex is BO.BlNullPropertyException)
            return "Some required information is missing. Please fill in all required fields and try again.";

        var msg = ex.Message?.Trim() ?? string.Empty;

        // Login / credentials
        if (msg.Contains("Invalid credentials", StringComparison.OrdinalIgnoreCase) ||
        msg.Contains("User not found", StringComparison.OrdinalIgnoreCase))
        {
            return "Sign in failed. Please check your User ID and password and try again.";
        }

        // Address / map / geocoding type errors (message-based fallback).
        if (msg.Contains("geocode", StringComparison.OrdinalIgnoreCase) ||
        msg.Contains("geocod", StringComparison.OrdinalIgnoreCase) ||
        msg.Contains("Could not geocode", StringComparison.OrdinalIgnoreCase) ||
        msg.Contains("address", StringComparison.OrdinalIgnoreCase) ||
        msg.Contains("coordinates", StringComparison.OrdinalIgnoreCase))
        {
            return "We couldn't recognize the address. Please check the address (street, number, city) and try again.";
        }

        // Extract values from common BL messages to help the user understand what was wrong.
        // Examples:
        // - "Invalid Israeli ID:123"
        // - "Invalid Israeli phone number format:050..."
        // - "Invalid email format: a@b"
        var extracted = TryExtractAfterColon(msg);

        if (msg.Contains("Israeli ID", StringComparison.OrdinalIgnoreCase) ||
        msg.Contains("Invalid ID", StringComparison.OrdinalIgnoreCase))
        {
            return extracted is null
            ? "The ID number is not valid. Please check it and try again."
            : $"The ID number '{extracted}' is not valid. Please check it and try again.";
        }

        if (msg.Contains("phone", StringComparison.OrdinalIgnoreCase))
        {
            return extracted is null
            ? "The phone number is not valid. Please enter a valid phone number and try again."
            : $"The phone number '{extracted}' is not valid. Please enter a valid phone number and try again.";
        }

        if (msg.Contains("email", StringComparison.OrdinalIgnoreCase))
        {
            return extracted is null
            ? "The email address is not valid. Please check it and try again."
            : $"The email address '{extracted}' is not valid. Please check it and try again.";
        }

        if (msg.Contains("password", StringComparison.OrdinalIgnoreCase) &&
        (msg.Contains("must be", StringComparison.OrdinalIgnoreCase) || msg.Contains("at least", StringComparison.OrdinalIgnoreCase)))
        {
            return "The password does not meet the requirements. Please choose a stronger password and try again.";
        }

        if (msg.Contains("cannot be negative", StringComparison.OrdinalIgnoreCase))
            return "This value cannot be negative. Please enter a positive number and try again.";

        if (msg.Contains("exceeds system limit", StringComparison.OrdinalIgnoreCase))
            return "The value you entered is above the allowed limit. Please lower it and try again.";

        // Fallback: if message looks user-facing, show it; otherwise show generic.
        if (!string.IsNullOrWhiteSpace(msg) && msg.Length <= 160 && !LooksTechnical(msg))
            return msg;

        return "Something went wrong. Please check the details and try again.";
    }

    private static string? TryExtractAfterColon(string msg)
    {
        var m = Regex.Match(msg, @":\s*(.+)$");
        if (!m.Success) return null;
        var value = m.Groups[1].Value.Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static bool LooksTechnical(string msg)
    {
        // Heuristics to avoid showing developer-centric messages.
        return msg.Contains("Exception", StringComparison.OrdinalIgnoreCase) ||
        msg.Contains("Stack", StringComparison.OrdinalIgnoreCase) ||
        msg.Contains("System.", StringComparison.OrdinalIgnoreCase) ||
        msg.Contains("at ", StringComparison.OrdinalIgnoreCase);
    }
}
