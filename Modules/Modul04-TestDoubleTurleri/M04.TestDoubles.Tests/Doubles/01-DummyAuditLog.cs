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
public sealed class DummyAuditLog : IAuditLog
{
    public void Write(string message)
    {
        // Kasıtlı olarak boş: bu bağımlılık senaryonun parçası değil.
    }
}
