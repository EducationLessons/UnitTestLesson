namespace M11.Layered.Core.Exceptions;

/// <summary>Bir iş kuralı ihlal edildiğinde fırlatılır (API'de 400'e dönüşür).</summary>
public sealed class BusinessException(string message) : Exception(message);
