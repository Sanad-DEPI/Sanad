using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using SANAD.Application.Features.Donations;
using SANAD.Application.Features.Reports;

namespace SANAD.Infrastructure.Reports;

public sealed class DonationReceiptPdfRenderer : IDonationReceiptPdfRenderer
{
    private const int RuleWidth = 34;

    static DonationReceiptPdfRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] Render(DonationReceiptDto receipt, ReportLanguage language)
    {
        ReportFonts.EnsureRegistered();

        var labels = ReceiptLabels.For(language);
        var rtl = language == ReportLanguage.Arabic;
        var issuedAt = receipt.ConfirmedAt ?? receipt.CreatedAt;
        var rule = new string('-', RuleWidth);

        var issuedUtc = new DateTimeOffset(DateTime.SpecifyKind(issuedAt, DateTimeKind.Utc));
        var metadata = new DocumentMetadata
        {
            Title = $"{labels.Title} {receipt.ReceiptNumber}",
            Author = receipt.OrganizationName,
            CreationDate = issuedUtc,
            ModifiedDate = issuedUtc
        };

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A6);
                page.Margin(18);
                page.DefaultTextStyle(style => BaseStyle(style));

                if (rtl)
                {
                    page.ContentFromRightToLeft();
                }

                page.Content().Column(column =>
                {
                    column.Spacing(6);

                    column.Item().AlignCenter().Text(receipt.OrganizationName).Bold().FontSize(15);
                    column.Item().AlignCenter().Text(labels.Title).Bold().FontSize(12);
                    column.Item().Text(rule);

                    Row(column, labels.ReceiptNumber, receipt.ReceiptNumber);
                    Row(column, labels.Date, FormatDate(issuedAt));
                    Row(column, labels.Donor, labels.DonorName(receipt.DonorDisplayName));
                    Row(column, labels.Purpose, receipt.Purpose);
                    column.Item().Text(rule);

                    Row(column, labels.Amount, FormatMoney(receipt.Amount, receipt.Currency), bold: true);
                    Row(column, labels.Fee, FormatMoney(receipt.FeeAmount, receipt.Currency));
                    Row(column, labels.Status, labels.StatusName(receipt.Status));
                    column.Item().Text(rule);

                    column.Item().AlignCenter().Text(labels.Thanks).Bold();
                    column.Item().AlignCenter().Text(labels.Footer).FontSize(8);
                });
            });
        }).WithMetadata(metadata);

        return document.GeneratePdf();
    }

    private static TextStyle BaseStyle(TextStyle style)
    {
        var sized = style.FontSize(10);

        if (ReportFonts.HasMono && ReportFonts.HasArabic)
        {
            return sized.FontFamily(ReportFonts.Mono).Fallback(fallback => fallback.FontFamily(ReportFonts.Arabic));
        }

        if (ReportFonts.HasMono)
        {
            return sized.FontFamily(ReportFonts.Mono);
        }

        if (ReportFonts.HasArabic)
        {
            return sized.FontFamily(ReportFonts.Arabic);
        }

        return sized;
    }

    private static void Row(ColumnDescriptor column, string label, string value, bool bold = false)
    {
        column.Item().Row(row =>
        {
            row.RelativeItem(2).Text(label);
            var text = row.RelativeItem(3).Text(value);
            if (bold)
            {
                text.Bold();
            }
        });
    }

    private static string FormatMoney(decimal amount, string currency) =>
        $"{amount.ToString("N2", System.Globalization.CultureInfo.InvariantCulture)} {currency}";

    private static string FormatDate(DateTime value) =>
        $"{DateTime.SpecifyKind(value, DateTimeKind.Utc):yyyy-MM-dd HH:mm} UTC";
}

internal sealed record ReceiptLabels(
    string Title,
    string ReceiptNumber,
    string Date,
    string Donor,
    string Purpose,
    string Amount,
    string Fee,
    string Status,
    string Thanks,
    string Footer,
    string GuestDonor,
    IReadOnlyDictionary<string, string> Statuses)
{
    public string DonorName(string value) =>
        string.Equals(value, "Guest donor", StringComparison.OrdinalIgnoreCase) ? GuestDonor : value;

    public string StatusName(string value) => Statuses.TryGetValue(value, out var name) ? name : value;

    public static ReceiptLabels For(ReportLanguage language) => language == ReportLanguage.Arabic ? Arabic : English;

    private static readonly ReceiptLabels English = new(
        "DONATION RECEIPT",
        "Receipt no.",
        "Date",
        "Donor",
        "Purpose",
        "Amount",
        "Payment fee",
        "Status",
        "Thank you for your donation.",
        "Generated electronically. Contains no card data.",
        "Guest donor",
        new Dictionary<string, string>
        {
            ["Succeeded"] = "Paid",
            ["Refunded"] = "Refunded",
            ["RefundPending"] = "Refund pending"
        });

    private static readonly ReceiptLabels Arabic = new(
        "إيصال تبرع",
        "رقم الإيصال",
        "التاريخ",
        "المتبرع",
        "الغرض",
        "المبلغ",
        "رسوم الدفع",
        "الحالة",
        "شكراً لتبرعك.",
        "صدر هذا الإيصال إلكترونياً ولا يحتوي على بيانات البطاقة.",
        "متبرع ضيف",
        new Dictionary<string, string>
        {
            ["Succeeded"] = "تم الدفع",
            ["Refunded"] = "تم الاسترداد",
            ["RefundPending"] = "الاسترداد قيد المراجعة"
        });
}
