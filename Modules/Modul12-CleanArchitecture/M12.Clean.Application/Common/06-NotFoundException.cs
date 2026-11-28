namespace M12.Clean.Application.Common;

/// <summary>Kayıt bulunamadı (API'de 404). İş kuralı değil, uygulama katmanı hatası.</summary>
public sealed class NotFoundException(string message) : Exception(message);
