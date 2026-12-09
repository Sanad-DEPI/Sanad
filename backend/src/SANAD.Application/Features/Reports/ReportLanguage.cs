namespace SANAD.Application.Features.Reports;

public enum ReportLanguage
{
    Arabic,
    English
}

public static class ReportLanguageResolver
{
    public static ReportLanguage Resolve(string? requested, string? acceptLanguage) =>
        Parse(requested)
        ?? Parse(FirstTag(acceptLanguage))
        ?? ReportLanguage.Arabic;

    private static ReportLanguage? Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var tag = value.Trim();
        if (tag.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
        {
            return ReportLanguage.Arabic;
        }

        if (tag.StartsWith("en", StringComparison.OrdinalIgnoreCase))
        {
            return ReportLanguage.English;
        }

        return null;
    }

    private static string? FirstTag(string? header)
    {
        if (string.IsNullOrWhiteSpace(header))
        {
            return null;
        }

        var first = header.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault();

        return first?.Split(';', StringSplitOptions.TrimEntries).FirstOrDefault();
    }
}
