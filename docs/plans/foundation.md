# Plan i zadania FND-01

Kolejność: 1) potwierdzić wersje .NET 10, Wolverine/EF Core, Npgsql, FluentValidation, OpenAPI i Testcontainers w oficjalnych źródłach i na minimalnym buildzie; przypiąć SDK/lockfile; 2) host, granica Platform/Modules, typed Wolverine i testowy moduł/probe w projekcie testowym; 3) Dockerfile + Compose z PostgreSQL, health/ready i test braku bazy; 4) workflow CI i udokumentowane dowody. Jedna logiczna paczka, odrębny branch. Proponowane lokalizacje: global.json, SportivoApi.sln, src/Host, src/Platform, src/Modules, tests/Architecture, tests/Integration, Dockerfile, compose.yaml, .github/workflows/api-ci.yml. Dokładne nazwy dopasować przy implementacji.

Kontrakt publiczny w tym PR ogranicza się do minimalnego health endpointu zgodnie z AC; brak modeli bazy użytkowej, migracji i kontraktów aplikacyjnych. Zakres ewentualnego Swagger tylko dev, jawnie zweryfikować poza dev. Test-plan: AC-01 clean restore/build i Compose smoke; AC-02 próba statusów przy dostępnej i niedostępnej bazie; AC-03 scoped invoke + test granic; AC-04 dokładny run i brak trasy Swagger w profilu niedeweloperskim; AC-05 oddzielna recenzja diffu i raport. Czas: około 3–5 osobodni w ramach Foundation. Ryzyko pierwszego kroku: zgodność pakietów, czas testów kontenerowych, zbyt wczesne stworzenie pełnego shared kernel.

Pierwszy test użytkowy po tym kroku będzie odrębnym FND-02: tożsamość w izolowanej domenie, dwa kluby i cofnięcie aktualnego grantu przed jakimkolwiek grafikiem/płatnościami.

## Zależności i ryzyka

- [Cykl wsparcia .NET](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core) i [PostgreSQL](https://www.postgresql.org/support/versioning/). SDK 10.0.405, runtime 10.0.16, Postgres 17.12. Przy aktualizacji odśwież również digest obrazów oraz lockfile.
- Metadane NuGet dla net10.0 i kompilacja Release hosta z [WolverineFx 7.3.0](https://www.nuget.org/packages/WolverineFx/7.3.0), RuntimeCompilation 7.3.0, [Npgsql 10.0.4](https://www.nuget.org/packages/Npgsql/10.0.4), [OpenAPI 10.0.16](https://www.nuget.org/packages/Microsoft.AspNetCore.OpenApi/10.0.16) i [Swagger UI 10.3.1](https://www.nuget.org/packages/Swashbuckle.AspNetCore.SwaggerUI/10.3.1). Dynamiczna kompilacja Wolverine zwiększa obraz i koszt startu. Przed produkcją ocenić generowanie statyczne.
- Osobny próbny build net10.0 w Cloud przeszedł dla [WolverineFx.EntityFrameworkCore 7.3.0](https://www.nuget.org/packages/WolverineFx.EntityFrameworkCore/7.3.0), EF Core i Relational 10.0.16, [dostawcy Npgsql 10.0.4](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL/10.0.4) i [FluentValidation 12.2.0](https://www.nuget.org/packages/FluentValidation/12.2.0). Bez testu zapisu lub outbox. Dodanie do aplikacji dopiero w odpowiednim slice.
- [Testcontainers.PostgreSql 4.17.0](https://www.nuget.org/packages/Testcontainers.PostgreSql/4.17.0) wymaga Docker. Graf referencji obejmuje bezpośrednie ProjectReference z plików csproj. Po dodaniu modułów rozszerzyć o kontrolę skompilowanych zależności.

## Ślad akceptacji

| AC | Dowód |
| --- | --- |
| 01 | README i API CI, locked restore, Release, Compose |
| 02 | HealthTests.Database_loss_only_affects_readiness oraz scripts/smoke.sh |
| 03 | ProbeTests na dwóch zakresach DI i BoundaryTests z przypadkami zakazanych referencji |
| 04 | HealthTests.Documentation_is_development_only, profil Production w Compose i workflow |
| 05 | Opis PR i raport dla SHA, niezależna weryfikacja koordynatora przed scaleniem |

## Wynik FND-01

[PR #2](https://github.com/szydlaczek/SportivoApi/pull/2) scalono jako
`79d9dd0c7b9c708ead22239cd9562dc231167ebe`.
[API CI #2](https://github.com/szydlaczek/SportivoApi/actions/runs/50925504229)
przeszło na head PR `31f6398a113ef71f881f3e9b85d79d36668b32c1`.
Log verify potwierdza 6 testów architektury i 5 integracyjnych, 0 błędów
i 0 pominięć. W Compose live/ready zwróciły 200/200, po zatrzymaniu bazy
200/503, Swagger i OpenAPI w Production zwróciły 404. Próba Directory
należy do FND-02a i nie wchodzi w te 11 testów.
