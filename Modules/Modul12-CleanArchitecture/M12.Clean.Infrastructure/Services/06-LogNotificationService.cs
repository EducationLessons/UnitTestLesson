using M12.Clean.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace M12.Clean.Infrastructure.Services;

/// <summary>Eğitim amaçlı bildirim: gerçek e-posta göndermek yerine loglar.</summary>
public sealed class LogNotificationService(ILogger<LogNotificationService> logger) : INotificationService
{
    public Task SendAsync(string email, string message, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Bildirim → {Email}: {Message}", email, message);
        return Task.CompletedTask;
    }
}
