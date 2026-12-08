namespace SANAD.Application.Common;

/// <summary>
/// Values encoded in an Egyptian National ID (FR-ID-2). The governorate code is extracted but not
/// checked against a list because the approved list is not defined in the requirements.
/// </summary>
public sealed record EgyptianNationalIdInfo(
    int Century,
    DateOnly BirthDate,
    string GovernorateCode,
    bool IsMale,
    int Age);

/// <summary>
/// Structural validation of the Egyptian National ID required by FR-ID-1..3: exactly 14 digits,
/// century digit, encoded birth date, governorate code and gender digit.
/// The check-digit algorithm and the governorate-code list remain undefined by the requirements,
/// so they are not enforced here. No raw National ID is included in an error message.
/// </summary>
public static class EgyptianNationalId
{
    public const int Length = 14;
    private const int MaximumAgeYears = 120;

    /// <summary>
    /// Validates and parses the value. Returns false with a user-safe reason when the value is
    /// malformed, not a real date, in the future, or older than a plausible lifetime.
    /// </summary>
    public static bool TryParse(
        string? value,
        DateOnly today,
        out EgyptianNationalIdInfo? info,
        out string? error)
    {
        info = null;
        error = null;

        var candidate = value?.Trim();
        if (string.IsNullOrEmpty(candidate) || candidate.Length != Length || !candidate.All(char.IsAsciiDigit))
        {
            error = "National ID must contain exactly 14 digits.";
            return false;
        }

        var centuryDigit = candidate[0] - '0';
        if (centuryDigit is not (2 or 3))
        {
            error = "National ID must start with 2 or 3 to identify the birth century.";
            return false;
        }

        var century = centuryDigit == 2 ? 1900 : 2000;
        var year = century + int.Parse(candidate.AsSpan(1, 2), System.Globalization.CultureInfo.InvariantCulture);
        var month = int.Parse(candidate.AsSpan(3, 2), System.Globalization.CultureInfo.InvariantCulture);
        var day = int.Parse(candidate.AsSpan(5, 2), System.Globalization.CultureInfo.InvariantCulture);

        if (month is < 1 or > 12 || day < 1 || day > DateTime.DaysInMonth(year, month))
        {
            error = "National ID contains an invalid birth date.";
            return false;
        }

        var birthDate = new DateOnly(year, month, day);
        if (birthDate > today)
        {
            error = "National ID birth date cannot be in the future.";
            return false;
        }

        var age = CalculateAge(birthDate, today);
        if (age > MaximumAgeYears)
        {
            error = "National ID birth date is not plausible.";
            return false;
        }

        var governorateCode = candidate.Substring(7, 2);
        var genderDigit = candidate[12] - '0';
        info = new EgyptianNationalIdInfo(century, birthDate, governorateCode, genderDigit % 2 == 1, age);
        return true;
    }

    /// <summary>Age in completed years on the supplied date (FR-ID-3).</summary>
    public static int CalculateAge(DateOnly birthDate, DateOnly today)
    {
        var age = today.Year - birthDate.Year;
        if (birthDate > today.AddYears(-age))
        {
            age--;
        }

        return Math.Max(0, age);
    }
}
