# SportivoApi

Robocza nazwa backendu wieloklubowej platformy do zarządzania treningami i członkostwem. API rozwijamy najpierw; [SportivoMobile](https://github.com/szydlaczek/SportivoMobile) jest osobnym repozytorium.

**Status:** FND-02 częściowo zaimplementowany. Host udostępnia sondy HTTP i obsługuje weryfikację JWT z Keycloak. Nadal nie udostępnia tras kont ani danych klubów.

- [Wizja](docs/PRODUCT_VISION.md) · [Research](docs/research/market-and-platform.md) · [Wymagania](docs/REQUIREMENTS.md)
- [Architektura](docs/ARCHITECTURE.md) · [Model domenowy](docs/DOMAIN_MODEL.md) · [Bezpieczeństwo](docs/SECURITY.md) · [Zagrożenia](docs/THREAT_MODEL.md)
- [Roadmapa](docs/ROADMAP.md) · [Testy](docs/TESTING_STRATEGY.md) · [Wdrożenie](docs/DEPLOYMENT.md)
- FND-01: [spec](docs/specifications/foundation.md) · [plan i zadania](docs/plans/foundation.md) · [stan projektu](docs/PROJECT_STATUS.md)
- FND-02: [research i wyniki](docs/research/directory-access.md) · [specyfikacja FND-02](docs/specifications/directory-access.md) · [plan](docs/plans/directory-access.md)

## Uruchomienie lokalne

Wymagane są Docker z Compose v2, Bash, OpenSSL, curl oraz SDK .NET 10.0.405
do pracy poza kontenerem. Testcontainers korzysta z lokalnego demona Docker.
Pełny zestaw testów wymaga także Chromium lub Chrome. Na Linuksie test
szuka kolejno `/usr/bin/chromium` i `/usr/bin/google-chrome`. Dla innej
lokalizacji ustaw `CHROMIUM_PATH` na ścieżkę do przeglądarki.

Z katalogu głównego czystego checkoutu wykonaj

```bash
dotnet restore --locked-mode -warnaserror
dotnet build -c Release --no-restore
dotnet test -c Release --no-build
dotnet package list --vulnerable --include-transitive --no-restore
export POSTGRES_PASSWORD="$(openssl rand -hex 24)"
docker compose up --build -d
bash scripts/smoke.sh
```

Skrypt czeka na gotowość, sprawdza profil Production, zatrzymuje lokalny
kontener db i ponownie go uruchamia. Po starcie bazy obie sondy powinny
ponownie zwracać 200. Baza nie wystawia portu na hoście. Zachowaj tę samą
sesję powłoki i hasło do usunięcia kontenerów.

```bash
curl -i http://127.0.0.1:5080/health/live
curl -i http://127.0.0.1:5080/health/ready
ASPNETCORE_ENVIRONMENT=Development docker compose up -d
curl -f http://127.0.0.1:5080/openapi/v1.json
```

Tylko w Development otwórz [Swagger UI](http://127.0.0.1:5080/swagger/index.html).
Po zakończeniu usuń wyłącznie lokalny zestaw i jego tymczasowe dane
przez `docker compose down -v`, następnie `unset POSTGRES_PASSWORD`.
Profil Production służy tu sprawdzeniu obrazu na localhost. Nie używaj
tej konfiguracji bazy do wdrożenia.

## Konfiguracja JWT Bearer

Bez sekcji `Keycloak` działają sondy i lokalna dokumentacja. Uwierzytelnienie
jest wyłączone, więc próba wejścia na chronioną trasę kończy się 401.
Compose zachowuje ten tryb. Aby włączyć weryfikację przy starcie hosta,
ustaw obie zmienne w procesie API.

| Zmienna | Wartość |
| --- | --- |
| `Keycloak__Issuer` | Dokładny HTTPS issuer realmu, np. `https://login.example.invalid/realms/sportivo` |
| `Keycloak__Audience` | Identyfikator API obecny w aud tokenu dostępu, np. `sportivo-api` |
| `Keycloak__AllowLoopbackHttp` | Opcjonalnie `true` wyłącznie w Development z liczbowym adresem loopback. Domyślnie `false`. |

Przykłady nie wskazują działających usług. Nie podawaj hasła ani sekretu klienta.
Niekompletne ustawienia i niedozwolony transport zatrzymują start. Discovery
i JWKS muszą być dostępne pod tym samym schematem, hostem i portem bez
przekierowań. Host pobiera metadane podczas weryfikacji tokenu. Readiness
nadal dotyczy PostgreSQL i nie potwierdza dostępności IdP.

API oczekuje podpisanego RS256 access tokenu z polem payload `typ=Bearer`.
W zakresie żądania `ICurrentActor.Identity` udostępnia tylko dokładne
`iss` i `sub` po weryfikacji. Brak aktora daje `null`. Chronione trasy
muszą używać `RequireAuthorization()`. W tym etapie takie trasy istnieją
wyłącznie w testach. Directory odczytuje aktywne członkostwa. Nie przyznaje uprawnień do operacji.

## Izolowany test OIDC

Po restore i buildzie Release uruchom testy OIDC i połączenia z Directory poleceniem

```bash
dotnet test tests/Integration -c Release --no-build --filter FullyQualifiedName~Sportivo.Integration.Oidc
```

Testcontainers uruchamia jednorazowe kontenery Keycloak i PostgreSQL.
Po jednym logowaniu PKCE test używa tego samego tokenu do odczytu
członkostw z bazy po migracji Directory.
Nie potrzeba Compose, ręcznego logowania ani własnych poświadczeń.
[Zakres testów i ograniczenia](docs/plans/directory-access.md) opisują
próbę na rzeczywistym potoku Host z trasami dodanymi wyłącznie przez testy. Pełny przebieg CI uruchamia te same testy.

## Directory i migracja

Host i Compose nie zakładają tabel automatycznie. Sonda readiness wykonuje
`SELECT 1` i nie sprawdza wersji schematu. Po kompilacji Release uruchom
testy Directory z lokalnym Dockerem. Każdy test używa własnej czystej bazy.

```bash
dotnet test tests/Integration -c Release --no-build --filter FullyQualifiedName~DirectoryTests
```

Do przeglądu SQL użyj narzędzia `dotnet-ef` 10.0.16. Z katalogu repozytorium
po aktualnym buildzie Release wykonaj poniższe polecenia. Nie wymagają
połączenia z bazą ani nie stosują zmian.

```bash
dotnet ef migrations has-pending-model-changes --project src/Modules/Directory --configuration Release --no-build
dotnet ef migrations script --project src/Modules/Directory --configuration Release --no-build --idempotent
```

[Zakres testów i ograniczenia](docs/plans/directory-access.md).
