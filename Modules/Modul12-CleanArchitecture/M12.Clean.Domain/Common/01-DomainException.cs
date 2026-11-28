namespace M12.Clean.Domain.Common;

/// <summary>Bir iş kuralı (değişmez) ihlal edildiğinde domain nesnesinin kendisi fırlatır.</summary>
public sealed class DomainException(string message) : Exception(message);
