using System.Text.RegularExpressions;

namespace UniversitySystem.Services;

public static class Validator
{
    public static string? ValidateStudent(string fullName, string groupCode, string? email, string? cardNumber)
    {
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length < 5)
            return "ПІБ студента має містити щонайменше 5 символів.";

        if (!Regex.IsMatch(groupCode.Trim(), @"^[А-ЯІЇЄҐA-Z]{2,5}-\d{2}$"))
            return "Шифр групи має відповідати формату (наприклад, ІПЗ-34).";

        if (!string.IsNullOrWhiteSpace(email) && !Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            return "Некоректний формат електронної пошти.";

        if (!string.IsNullOrWhiteSpace(cardNumber) && cardNumber.Trim().Length < 4)
            return "Номер студентського квитка занадто короткий.";

        return null;
    }

    public static bool HasRole(HttpRequest request, string requiredRole)
    {
        var role = request.Headers["X-User-Role"].ToString();
        return string.Equals(role, requiredRole, StringComparison.OrdinalIgnoreCase);
    }

    public static bool HasAnyRole(HttpRequest request, params string[] allowedRoles)
    {
        var role = request.Headers["X-User-Role"].ToString();
        return allowedRoles.Any(r => string.Equals(role, r, StringComparison.OrdinalIgnoreCase));
    }
}