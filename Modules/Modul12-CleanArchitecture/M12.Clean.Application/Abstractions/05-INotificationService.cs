namespace M12.Clean.Application.Abstractions;

public interface INotificationService
{
    Task SendAsync(string email, string message, CancellationToken cancellationToken = default);
}
