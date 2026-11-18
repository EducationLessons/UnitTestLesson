namespace M09.IntegrationApi.E2E.Tests.Infrastructure;

/// <summary>
/// Gerçek sunucu + tarayıcı kurulumu PAHALIDIR: tüm E2E sınıfları tek örneği paylaşır.
/// Bedeli: bu sınıflar sırayla çalışır ve her test kendi verisini sıfırlar.
/// </summary>
[CollectionDefinition(Name)]
public sealed class E2ECollection : ICollectionFixture<BooksAppServer>
{
    public const string Name = "Books E2E";
}
