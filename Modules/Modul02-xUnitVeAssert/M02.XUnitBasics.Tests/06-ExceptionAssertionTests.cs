using M02.XUnitBasics;

namespace M02.XUnitBasics.Tests;

/// <summary>
/// KONU 08 — "İstisnaları senkron ve asenkron test etmek"
///
///   Assert.Throws&lt;T&gt;        → senkron delegate, TAM tip eşleşmesi
///   Assert.ThrowsAny&lt;T&gt;     → T veya türevleri
///   await Assert.ThrowsAsync&lt;T&gt; → asenkron işlemler
///
/// UNUTMAYIN: ThrowsAsync'i await ETMEZSENİZ test yanlışlıkla geçer!
/// </summary>
public class ExceptionAssertionTests
{
    [Fact]
    public void Reserve_WithMoreThanStock_ThrowsInvalidOperation()
    {
        var product = new Product("KLAVYE-01", "Mekanik Klavye", 750m, stock: 2);

        var exception = Assert.Throws<InvalidOperationException>(() => product.Reserve(5));

        // Mesaj metnini yalnızca kullanıcıya/çağırana gösteriliyorsa doğrulayın.
        // Aksi halde mesaj değişince test boş yere kırılır.
        Assert.Contains("Yetersiz stok", exception.Message);
    }

    [Fact]
    public void Reserve_WithZeroQuantity_ThrowsArgumentOutOfRange()
    {
        var product = new Product("KLAVYE-01", "Mekanik Klavye", 750m, stock: 2);

        // ArgumentOutOfRangeException, ArgumentException'dan türer.
        // ThrowsAny ile hiyerarşiyi kabul edebiliriz.
        Assert.ThrowsAny<ArgumentException>(() => product.Reserve(0));
    }

    [Fact]
    public async Task LoadAsync_WhenServiceIsDown_ThrowsHttpRequestException()
    {
        var client = new RemoteCatalogClient(isAvailable: false);

        // DİKKAT: await şart!
        await Assert.ThrowsAsync<HttpRequestException>(() => client.LoadAsync("MOUSE-01"));
    }

    [Fact]
    public async Task LoadAsync_WhenCancelled_ThrowsOperationCanceled()
    {
        var client = new RemoteCatalogClient(isAvailable: true);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => client.LoadAsync("MOUSE-01", cts.Token));
    }

    [Fact]
    public async Task LoadAsync_WhenServiceIsUp_DoesNotThrow()
    {
        var client = new RemoteCatalogClient(isAvailable: true);

        var product = await client.LoadAsync("MOUSE-01");

        Assert.Equal("MOUSE-01", product.ProductCode);
    }
}
