namespace OTMS.Blazor.Services;

using System.Text.RegularExpressions;

public static class InputValidation
{
    private static readonly Regex EmailRegex = new(@"^[A-Za-z0-9.!#$%&'*+/=?^_`{|}~-]+@[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?(?:\.[A-Za-z0-9](?:[A-Za-z0-9-]{0,61}[A-Za-z0-9])?)+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly Regex PhoneAllowedRegex = new(@"^[0-9+\-\s()]+$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static bool IsValidEmail(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return true;
        return EmailRegex.IsMatch(value.Trim());
    }

    public static bool IsValidPhone(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return true;
        var v = value.Trim();
        if (!PhoneAllowedRegex.IsMatch(v)) return false;
        var digits = new string(v.Where(char.IsDigit).ToArray());
        return digits.Length >= 7 && digits.Length <= 15;
    }

    public static string? ValidateContactFields(string? phone = null, string? email = null, string phoneLabel = "Phone number", string emailLabel = "Email")
    {
        if (!IsValidPhone(phone)) return $"{phoneLabel} is invalid. Use 7-15 digits (you may include +, spaces, - or parentheses).";
        if (!IsValidEmail(email)) return $"{emailLabel} is invalid.";
        return null;
    }
}
