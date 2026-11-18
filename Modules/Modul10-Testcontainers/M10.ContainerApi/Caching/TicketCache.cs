using System.Text.Json;
using M10.ContainerApi.Domain;
using StackExchange.Redis;

namespace M10.ContainerApi.Caching;

/// <summary>Önbellek sınırı.</summary>
public interface ITicketCache
{
    Task<Ticket?> GetAsync(string reference, CancellationToken cancellationToken = default);

    Task SetAsync(Ticket ticket, TimeSpan ttl, CancellationToken cancellationToken = default);

    Task<bool> RemoveAsync(string reference, CancellationToken cancellationToken = default);
}

/// <summary>
/// Redis tabanlı önbellek.
///
/// Serileştirme, anahtar biçimi ve TTL davranışı GERÇEK Redis ile test edilmelidir.
/// Bellek içi bir sözlük, TTL süresinin dolmasını veya Redis'in bayt semantiğini
/// taklit edemez.
/// </summary>
public sealed class RedisTicketCache(IConnectionMultiplexer connection) : ITicketCache
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static string KeyFor(string reference) => $"ticket:{reference}";

    public async Task<Ticket?> GetAsync(string reference, CancellationToken cancellationToken = default)
    {
        var value = await connection.GetDatabase().StringGetAsync(KeyFor(reference));

        return value.IsNullOrEmpty
            ? null
            : JsonSerializer.Deserialize<Ticket>((string)value!, JsonOptions);
    }

    public Task SetAsync(Ticket ticket, TimeSpan ttl, CancellationToken cancellationToken = default) =>
        connection.GetDatabase().StringSetAsync(
            KeyFor(ticket.Reference),
            JsonSerializer.Serialize(ticket, JsonOptions),
            ttl);

    public Task<bool> RemoveAsync(string reference, CancellationToken cancellationToken = default) =>
        connection.GetDatabase().KeyDeleteAsync(KeyFor(reference));
}
