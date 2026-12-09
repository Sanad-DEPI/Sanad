using QuestPDF.Drawing;

namespace SANAD.Infrastructure.Reports;

internal static class ReportFonts
{
    public const string Mono = "IBM Plex Mono";
    public const string Arabic = "IBM Plex Sans Arabic";

    private static readonly object Gate = new();
    private static bool _registered;

    public static bool HasMono { get; private set; }

    public static bool HasArabic { get; private set; }

    public static void EnsureRegistered()
    {
        if (_registered)
        {
            return;
        }

        lock (Gate)
        {
            if (_registered)
            {
                return;
            }

            var directory = Path.Combine(AppContext.BaseDirectory, "Reports", "Fonts");

            var monoRegular = Register(directory, "IBMPlexMono-Regular.ttf");
            var monoBold = Register(directory, "IBMPlexMono-Bold.ttf");
            var arabicRegular = Register(directory, "IBMPlexSansArabic-Regular.ttf");
            var arabicBold = Register(directory, "IBMPlexSansArabic-Bold.ttf");

            HasMono = monoRegular && monoBold;
            HasArabic = arabicRegular && arabicBold;
            _registered = true;
        }
    }

    private static bool Register(string directory, string fileName)
    {
        var path = Path.Combine(directory, fileName);
        if (!File.Exists(path))
        {
            return false;
        }

        using var stream = File.OpenRead(path);
        FontManager.RegisterFont(stream);
        return true;
    }
}
