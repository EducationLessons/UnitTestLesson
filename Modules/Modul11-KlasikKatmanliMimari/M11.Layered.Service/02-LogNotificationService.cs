using M11.Layered.Core.Services;
using Microsoft.Extensions.Logging;

namespace M11.Layered.Service;

/// <summary>Eğitim amaçlı bildirim: gerçek e-posta göndermek yerine loglar.</summary>
public sealed class LogNotificationService(ILogger<LogNotificationService> logger) : INotificationService
{
    public Task SendAsync(string email, string message)
    {
        logger.LogInformation("Bildirim → {Email}: {Message}", email, message);
        return Task.CompletedTask;
    }
}
