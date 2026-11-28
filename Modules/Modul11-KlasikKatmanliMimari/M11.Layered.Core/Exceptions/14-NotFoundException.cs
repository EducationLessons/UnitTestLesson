namespace M11.Layered.Core.Exceptions;

/// <summary>İstenen kayıt bulunamadığında fırlatılır (API'de 404'e dönüşür).</summary>
public sealed class NotFoundException(string message) : Exception(message);
