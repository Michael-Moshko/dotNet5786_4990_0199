using System;
using System.Diagnostics;
using System.Windows;

namespace PL;

/// <summary>
/// Centralized helper for user-facing dialogs.
/// Keeps UI messages consistent and avoids leaking technical details to the client.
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
 /// </summary>
 internal static void Error(Exception ex, string userMessage, string title = "Error")
 {
 Debug.WriteLine($"[UI ERROR] {title}: {userMessage}");
 Debug.WriteLine(ex);
 Error(userMessage, title);
 }

 /// <summary>
 /// Converts known BL exceptions/messages into clear, user-friendly guidance.
 /// </summary>
 internal static string ToUserMessage(Exception ex)
 {
 var msg = ex.Message?.Trim() ?? string.Empty;

 // Address / map / geocoding type errors
 if (msg.Contains("address", StringComparison.OrdinalIgnoreCase) ||
 msg.Contains("coordinates", StringComparison.OrdinalIgnoreCase) ||
 msg.Contains("geocode", StringComparison.OrdinalIgnoreCase))
 {
 return "We couldn't recognize the address. Please check the address (street, number, city) and try again.";
 }

 // Common ID / phone / email validations (coming from BL)
 if (msg.Contains("Israeli ID", StringComparison.OrdinalIgnoreCase) ||
 msg.Contains("Invalid ID", StringComparison.OrdinalIgnoreCase))
 return "The ID number is not valid. Please check it and try again.";

 if (msg.Contains("phone", StringComparison.OrdinalIgnoreCase))
 return "The phone number is not valid. Please enter a valid phone number and try again.";

 if (msg.Contains("email", StringComparison.OrdinalIgnoreCase))
 return "The email address is not valid. Please check it and try again.";

 if (msg.Contains("password", StringComparison.OrdinalIgnoreCase) && msg.Contains("must be", StringComparison.OrdinalIgnoreCase))
 return "The password does not meet the requirements. Please choose a stronger password and try again.";

 // Fallback: show original message if it looks user-facing, otherwise generic.
 if (!string.IsNullOrWhiteSpace(msg) && msg.Length <=160)
 return msg;

 return "Something went wrong. Please check the details and try again.";
 }
}
