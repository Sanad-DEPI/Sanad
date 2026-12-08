using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using SANAD.Application.Features.Audit;
using SANAD.Application.Features.Module5;
using SANAD.Application.Features.Reports;
using SANAD.Infrastructure.Persistence.Repositories;
using SANAD.Infrastructure.Services;

namespace SANAD.Infrastructure;

public static class Module5DependencyInjection
{
    public static IServiceCollection AddModule5Core(
        this IServiceCollection services,
        IConfiguration? configuration = null)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AuditLogAppendOnlyInterceptor>();
        services.AddScoped<IModule5Store, Module5Store>();
        services.AddScoped<INotificationOutboxService, NotificationOutboxService>();
        services.AddScoped<INotificationPreferenceService, NotificationPreferenceService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IStaffAuditWriter, StaffAuditWriter>();
        services.AddScoped<IAuditTrail, AuditTrail>();
        services.AddScoped<IDashboardReportService, DashboardReportService>();
        services.AddScoped<IBusinessNotificationPublisher, BusinessNotificationPublisher>();

        // No external provider is selected yet; the mock keeps the email workflow complete.
        services.AddScoped<IEmailSender, MockEmailSender>();

        var workerOptions = new NotificationOutboxWorkerOptions();
        configuration?
            .GetSection(NotificationOutboxWorkerOptions.SectionName)
            .Bind(workerOptions);
        services.AddSingleton(workerOptions);
        services.AddHostedService<NotificationOutboxWorker>();

        return services;
    }
}
