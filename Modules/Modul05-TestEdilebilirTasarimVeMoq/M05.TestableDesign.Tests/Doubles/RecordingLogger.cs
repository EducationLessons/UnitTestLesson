using Microsoft.Extensions.Logging;

namespace M05.TestableDesign.Tests.Doubles;

/// <summary>Kaydedilmiş tek bir log satırı.</summary>
public sealed record LogEntry(LogLevel Level, EventId EventId, string Message, IReadOnlyDictionary<string, object?> State);

/// <summary>
/// KONU 10 — "ILogger'ı log sözleşmesi üzerinden doğrula"
///
/// ILogger.Log(...) generic ve karmaşık bir imzaya sahiptir; Moq ile doğrulaması
/// okunması zor ifadeler üretir. Küçük bir KAYDEDİCİ (recording) logger,
/// aynı işi çok daha okunaklı yapar.
///
/// Ne doğrulanmalı?
///   ✅ LogLevel ve EventId       → sözleşmenin parçası (alarm/metric bunlara bakar)
///   ✅ Yapılandırılmış özellikler → {CouponCode} gibi
///   ❌ Tüm formatlanmış metin     → mesaj cümlesi değişince test boş yere kırılır
/// </summary>
public sealed class RecordingLogger<T> : ILogger<T>
{
    private readonly List<LogEntry> _entries = [];

    public IReadOnlyList<LogEntry> Entries => _entries;

    public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        // Yapılandırılmış özellikleri sözlüğe çeviriyoruz: asıl sözleşme budur.
        var properties = state is IReadOnlyList<KeyValuePair<string, object?>> values
            ? values.ToDictionary(kv => kv.Key, kv => kv.Value)
            : [];

        _entries.Add(new LogEntry(logLevel, eventId, formatter(state, exception), properties));
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();
        public void Dispose() { }
    }
}
