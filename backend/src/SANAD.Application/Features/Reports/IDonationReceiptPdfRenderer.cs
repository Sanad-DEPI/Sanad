using SANAD.Application.Features.Donations;

namespace SANAD.Application.Features.Reports;

public interface IDonationReceiptPdfRenderer
{
    byte[] Render(DonationReceiptDto receipt, ReportLanguage language);
}
