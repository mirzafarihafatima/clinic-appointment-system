using System.Text.RegularExpressions;

namespace Clinic.Domain.Common;

/// <summary>
/// Small helpers that keep entity constructors readable.
/// </summary>
internal static partial class Guard
{
    public static string Required(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{field} is required.");

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new DomainException($"{field} must be {maxLength} characters or fewer.");

        return trimmed;
    }

    public static string? Optional(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new DomainException($"{field} must be {maxLength} characters or fewer.");

        return trimmed;
    }

    public static string Phone(string? value)
    {
        var phone = Required(value, "Phone number", 20);
        if (!PhoneRegex().IsMatch(phone))
            throw new DomainException("Phone number may contain only digits, spaces, '+' and '-', and must have 7 to 15 digits.");

        return phone;
    }

    public static string? Email(string? value)
    {
        var email = Optional(value, "Email", 200);
        if (email is not null && !EmailRegex().IsMatch(email))
            throw new DomainException("Email address is not valid.");

        return email;
    }

    [GeneratedRegex(@"^\+?(?:[\s-]?\d){7,15}$")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();
}
