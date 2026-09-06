namespace M09.IntegrationApi.Tests.Infrastructure;

/// <summary>
/// KONU 08 — Entegrasyon testlerini ayrı tutmak ve pahalı kaynağı paylaşmak.
///
/// WebApplicationFactory + SQLite bağlantısı PAHALI kurulumlardır.
/// Collection fixture ile tüm test sınıfları arasında TEK ÖRNEK paylaşıyoruz.
///
/// BEDELİ: bu koleksiyondaki sınıflar paralel çalışmaz ve VERİYİ PAYLAŞIR.
/// Bu yüzden her test kendi verisini ResetDatabaseAsync ile SIFIRLAR.
/// </summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<BooksApiFactory>
{
    public const string Name = "Books API";
}
