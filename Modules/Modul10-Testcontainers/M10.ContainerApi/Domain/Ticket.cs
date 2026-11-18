namespace M10.ContainerApi.Domain;

/// <summary>Destek talebi önceliği.</summary>
public enum TicketPriority { Low = 0, Normal = 1, High = 2, Critical = 3 }

/// <summary>Destek talebi.</summary>
public sealed class Ticket
{
    public int Id { get; set; }

    /// <summary>İş tarafındaki benzersiz referans (ör. DST-2026-0001).</summary>
    public string Reference { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string CustomerEmail { get; set; } = string.Empty;

    public TicketPriority Priority { get; set; }

    /// <summary>PostgreSQL'de timestamptz olarak saklanır (UTC).</summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Etiketler — PostgreSQL'in dizi (array) tipiyle saklanır.</summary>
    public List<string> Tags { get; set; } = [];
}
