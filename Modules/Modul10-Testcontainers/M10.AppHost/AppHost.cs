// KONU 07 — "Dağıtık uygulamayı .NET Aspire ile test et"
//
// AppHost, uygulamanın kaynak grafiğidir: hangi container'lar çalışır,
// API hangi bağlantı dizelerini alır, kim kimi bekler.
// Testcontainers'ta bu kurulumu test fixture'ında ELLE yazıyorduk;
// Aspire'da üretimdeki geliştirme kurulumuyla AYNI tanım teste de hizmet eder.

var builder = DistributedApplication.CreateBuilder(args);

// İmaj etiketleri Testcontainers fixture'ıyla aynı ve SABİT: "latest" yok.
var postgres = builder.AddPostgres("postgres")
    .WithImageTag("17-alpine");

var ticketsDb = postgres.AddDatabase("tickets");

var redis = builder.AddRedis("redis")
    .WithImageTag("7-alpine");

// API, bağlantı dizelerini mevcut adlarıyla ("Postgres", "Redis") alır;
// böylece Program.cs'de Aspire'a özel kod gerekmez.
// API projesinde launchSettings.json yok; HTTP uç noktasını burada AÇIKÇA tanımlıyoruz.
// Project v2: proje, üretilen Projects.* tipi yerine AppHost'a göre YOLU ile eklenir.
// AddDotnetProject henüz deneysel (ASPIREDOTNETPROJECT001); uyarı yalnızca bu bildirim için kapatılır.
#pragma warning disable ASPIREDOTNETPROJECT001
builder.AddDotnetProject("api", "../M10.ContainerApi/M10.ContainerApi.csproj")
    .WithHttpEndpoint()
    .WithReference(ticketsDb, connectionName: "Postgres")
    .WithReference(redis, connectionName: "Redis")
    .WithEnvironment("Database__MigrateOnStartup", "true")
    .WithHttpHealthCheck("/health")
    .WaitFor(ticketsDb)
    .WaitFor(redis);
#pragma warning restore ASPIREDOTNETPROJECT001

builder.Build().Run();
