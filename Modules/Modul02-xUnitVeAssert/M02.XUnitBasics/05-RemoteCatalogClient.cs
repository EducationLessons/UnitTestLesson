namespace M02.XUnitBasics;

/// <summary>
/// Asenkron istisna assert'lerini (Assert.ThrowsAsync) göstermek için
/// kasıtlı olarak hata üreten sahte bir uzak servis istemcisi.
/// </summary>
public sealed class RemoteCatalogClient(bool isAvailable)
{
    public async Task<Product> LoadAsync(string productCode, CancellationToken cancellationToken = default)
    {
        // Gerçek bir I/O beklemesini temsil eden minimum asenkron sınır.
        await Task.Yield();
        cancellationToken.ThrowIfCancellationRequested();

        if (!isAvailable)
        {
            throw new HttpRequestException("Katalog servisine ulaşılamıyor.");
        }

        return new Product(productCode, "Uzak Ürün", 199.90m, 10);
    }
}
