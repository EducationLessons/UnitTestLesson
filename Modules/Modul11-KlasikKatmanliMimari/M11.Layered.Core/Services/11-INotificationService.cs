namespace M11.Layered.Core.Services;

/// <summary>Müşteriye bildirim gönderir (e-posta, SMS...).</summary>
public interface INotificationService
{
    Task SendAsync(string email, string message);
}
