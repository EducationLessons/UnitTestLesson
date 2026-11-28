using M04.TestDoubles.Ports;

namespace M04.TestDoubles.Tests.Doubles;

/// <summary>
/// DUMMY — "geçilir ama kullanılmaz".
///
/// Constructor bir IAuditLog istiyor diye bir şey vermek zorundayız;
/// ama testin doğruladığı davranışla hiçbir ilgisi yok.
/// Bu yüzden en basit, HİÇBİR ŞEY YAPMAYAN uygulamayı veriyoruz.
///
/// Dummy'yi asla doğrulamayın (Verify etmeyin) — zaten umursamadığımız şey odur.
/// </summary>
// Dummy için diğer tipik adaylar (audit log dışında):
//   • ILogger<T>            → NullLogger<T>.Instance hazır bir dummy'dir:
//                             var sut = new OrderService(..., NullLogger<OrderService>.Instance);
//                             (using Microsoft.Extensions.Logging.Abstractions;)
//                             Benzerleri: NullLoggerFactory.Instance, NullLoggerProvider.Instance.
//   • IMetrics / ITelemetry → sayaç/süre ölçümü; iş kuralıyla ilgisi yok.
//   • ICache                → yalnızca performans içinse dummy olur.
//   • IEventPublisher       → o testte yayınlanan olay doğrulanmıyorsa dummy;
//                             doğrulanıyorsa aynı bağımlılık MOCK olur.
//   • IFeatureFlags         → test, bayrağın etkilemediği yolu çalıştırıyorsa.
//   • ICurrentUser          → test, kullanıcı bilgisine hiç dokunmuyorsa.
//   • TimeProvider / IClock → zaman yalnızca damga içinse dummy; sonucu
//                             etkiliyorsa STUB olur.
//
// İpucu: "Bu yola hiç girilmemeli" diyorsanız dummy'nin içinde
// throw new NotImplementedException() kullanabilirsiniz; çağrılırsa test patlar.
public sealed class DummyAuditLog : IAuditLog
{
    public void Write(string message)
    {
        // Kasıtlı olarak boş: bu bağımlılık senaryonun parçası değil.
    }
}