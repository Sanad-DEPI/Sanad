using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SANAD.Application.Features.Module5;
using SANAD.Infrastructure.Persistence.Repositories;

namespace SANAD.Infrastructure;

public static class Module5DependencyInjection
{
    public static IServiceCollection AddModule5Core(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<Services.AuditLogAppendOnlyInterceptor>();
        services.AddScoped<IModule5Store, Module5Store>();
        services.AddScoped<INotificationOutboxService, NotificationOutboxService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IStaffAuditWriter, StaffAuditWriter>();
        return services;
    }
}
