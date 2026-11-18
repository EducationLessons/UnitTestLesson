using System.Reflection;
using FluentAssertions;
using M08.LayeredDdd.Domain.Entities;
using NetArchTest.Rules;

namespace M08.LayeredDdd.Tests.Architecture;

/// <summary>
/// KONU 10 — "Mimari testler bağımlılık kurallarını ÇALIŞTIRILABİLİR yapar"
///
/// Mimari kararlar genellikle bir wiki sayfasında yazar ve zamanla ihlal edilir.
/// NetArchTest (veya ArchUnitNET) ile bu kuralları TESTE dönüştürürüz:
/// ihlal olduğu anda build kırılır, kod incelemesine kalmaz.
///
/// Onion/Clean mimarisinin temel kuralı: BAĞIMLILIKLAR İÇERİ DOĞRU AKAR.
///   Infrastructure → Application → Domain
///   Domain hiçbir şeyi TANIMAZ.
///
/// Not: Bu projede katmanlar NAMESPACE ile temsil ediliyor. Gerçek projede
/// ayrı assembly'ler kullanılır ve kurallar assembly bazında yazılır.
/// </summary>
public class ArchitectureTests
{
    private static readonly Assembly ProductionAssembly = typeof(Order).Assembly;

    private const string DomainNamespace = "M08.LayeredDdd.Domain";
    private const string ApplicationNamespace = "M08.LayeredDdd.Application";
    private const string InfrastructureNamespace = "M08.LayeredDdd.Infrastructure";

    [Fact]
    public void Domain_ShouldNotDependOnApplication()
    {
        // Alan katmanı, kendisini kullanan katmanı TANIMAMALIDIR.
        var result = Types.InAssembly(ProductionAssembly)
            .That().ResideInNamespace(DomainNamespace)
            .ShouldNot().HaveDependencyOn(ApplicationNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "kural ihlali yapan tipler: {0}",
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Domain_ShouldNotDependOnInfrastructure()
    {
        var result = Types.InAssembly(ProductionAssembly)
            .That().ResideInNamespace(DomainNamespace)
            .ShouldNot().HaveDependencyOn(InfrastructureNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "kural ihlali yapan tipler: {0}",
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Application_ShouldNotDependOnInfrastructure()
    {
        // Kullanım senaryoları PORT'lara bağımlıdır, ADAPTÖR'lere değil.
        var result = Types.InAssembly(ProductionAssembly)
            .That().ResideInNamespace(ApplicationNamespace)
            .ShouldNot().HaveDependencyOn(InfrastructureNamespace)
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "kural ihlali yapan tipler: {0}",
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Domain_ShouldNotDependOnEntityFrameworkOrAspNetCore()
    {
        // Alan modeli teknoloji bağımsız kalmalıdır.
        var result = Types.InAssembly(ProductionAssembly)
            .That().ResideInNamespace(DomainNamespace)
            .ShouldNot().HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "kural ihlali yapan tipler: {0}",
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void Domain_ShouldNotDependOnCqrsOrDependencyInjection()
    {
        // Komut/handler/pipeline altyapısı bir UYGULAMA kaygısıdır; alan modeli onu TANIMAMALIDIR.
        var result = Types.InAssembly(ProductionAssembly)
            .That().ResideInNamespace(DomainNamespace)
            .ShouldNot().HaveDependencyOnAny($"{ApplicationNamespace}.Cqrs", "Microsoft.Extensions.DependencyInjection")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "kural ihlali yapan tipler: {0}",
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void CqrsInfrastructure_ShouldNotKnowConcreteUseCases()
    {
        // Genel altyapı (dispatcher, behavior) belirli kullanım senaryolarını TANIMAZ;
        // bağımlılık ters yöndedir: UseCases → Cqrs.
        var result = Types.InAssembly(ProductionAssembly)
            .That().ResideInNamespace($"{ApplicationNamespace}.Cqrs")
            .ShouldNot().HaveDependencyOn($"{ApplicationNamespace}.UseCases")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "kural ihlali yapan tipler: {0}",
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void CommandHandlers_ShouldResideInUseCases()
    {
        // Handler bulmak için tahmin gerekmesin: hepsi tek bir yerde.
        var result = Types.InAssembly(ProductionAssembly)
            .That().HaveNameEndingWith("Handler")
            .And().AreClasses()
            .Should().ResideInNamespace($"{ApplicationNamespace}.UseCases")
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "yanlış yerdeki handler'lar: {0}",
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void DomainEvents_ShouldBeSealed()
    {
        // Alan olayları geçmişte olmuş bir gerçeği anlatır; kalıtımla genişletilmemeli.
        var result = Types.InAssembly(ProductionAssembly)
            .That().ResideInNamespace($"{DomainNamespace}.Events")
            .And().AreClasses()
            .Should().BeSealed()
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "sealed olmayan olaylar: {0}",
            string.Join(", ", result.FailingTypeNames ?? []));
    }

    [Fact]
    public void ApplicationPorts_ShouldBeInterfaces()
    {
        // Ports klasöründeki her şey bir SÖZLEŞME olmalıdır.
        var result = Types.InAssembly(ProductionAssembly)
            .That().ResideInNamespace($"{ApplicationNamespace}.Ports")
            .And().DoNotHaveNameEndingWith("Command")
            .And().DoNotHaveNameEndingWith("Result")
            .Should().BeInterfaces()
            .GetResult();

        result.IsSuccessful.Should().BeTrue(
            "arayüz olmayan port tipleri: {0}",
            string.Join(", ", result.FailingTypeNames ?? []));
    }
}
