# SportivoApi

Robocza nazwa backendu wieloklubowej platformy do zarządzania treningami i członkostwem. API rozwijamy najpierw; [SportivoMobile](https://github.com/szydlaczek/SportivoMobile) jest osobnym repozytorium.

**Status:** FND-01 scalony. Host udostępnia wyłącznie sondy HTTP. Konta, dane klubów i migracje pozostają poza zakresem.

- [Wizja](docs/PRODUCT_VISION.md) · [Research](docs/research/market-and-platform.md) · [Wymagania](docs/REQUIREMENTS.md)
- [Architektura](docs/ARCHITECTURE.md) · [Model domenowy](docs/DOMAIN_MODEL.md) · [Bezpieczeństwo](docs/SECURITY.md) · [Zagrożenia](docs/THREAT_MODEL.md)
- [Roadmapa](docs/ROADMAP.md) · [Testy](docs/TESTING_STRATEGY.md) · [Wdrożenie](docs/DEPLOYMENT.md)
- FND-01: [spec](docs/specifications/foundation.md) · [plan i zadania](docs/plans/foundation.md) · [stan projektu](docs/PROJECT_STATUS.md)
- FND-02a, próba poza hostem: [research i wyniki](docs/research/directory-access.md) · [specyfikacja FND-02](docs/specifications/directory-access.md) · [plan](docs/plans/directory-access.md)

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

## Izolowany test OIDC

Po restore i buildzie Release uruchom oba testy AC-01 poleceniem

```bash
dotnet test tests/Integration -c Release --no-build --filter FullyQualifiedName~Sportivo.Integration.Oidc
```

Testcontainers uruchamia jednorazowy Keycloak z syntetycznym kontem.
Nie potrzeba Compose, ręcznego logowania ani własnych poświadczeń.
[Zakres testów i ograniczenia](docs/plans/directory-access.md) dotyczą
wyłącznie hosta testowego. Pełny przebieg CI uruchamia te same testy.
